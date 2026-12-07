using Domain.Contracts.Import;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Import;

public class ConfirmSpreadsheetImportHandler
{
    private static readonly HashSet<string> AllowedUnits = new(StringComparer.OrdinalIgnoreCase)
    {
        "g", "ml", "un"
    };

    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public ConfirmSpreadsheetImportHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<ConfirmSpreadsheetImportResultDto>> Handle(
        ConfirmSpreadsheetImportRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null)
            return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Dados de importação não informados.");

        var productStrategy = (request.DuplicateProductStrategy ?? "skip").Trim();
        if (productStrategy != "skip" && productStrategy != "updatePrice")
            return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Estratégia de duplicidade de insumos inválida.");

        var recipeStrategy = (request.DuplicateRecipeStrategy ?? "skip").Trim();
        if (recipeStrategy != "skip" && recipeStrategy != "createCopy")
            return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Estratégia de duplicidade de receitas inválida.");

        if (request.Products.Count == 0 && request.Recipes.Count == 0 && request.GlobalSettings == null)
            return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Selecione ao menos um insumo, receita ou configuração para importar.");

        foreach (var p in request.Products)
        {
            if (string.IsNullOrWhiteSpace(p.Name))
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Todos os insumos precisam ter nome preenchido.");
            if (p.PackageQuantity < 1m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"O insumo '{p.Name}' precisa ter quantidade da embalagem maior ou igual a 1.");
            if (p.Price < 0m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"O insumo '{p.Name}' não pode ter preço negativo.");
            if (p.UnitWeightGrams.HasValue && p.UnitWeightGrams.Value < 0m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"O insumo '{p.Name}' não pode ter peso por unidade negativo.");

            var normalizedUnit = string.IsNullOrWhiteSpace(p.Unit) ? "g" : p.Unit.Trim().ToLowerInvariant();
            if (!AllowedUnits.Contains(normalizedUnit))
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"Unidade inválida ('{p.Unit}') no insumo '{p.Name}'. Utilize g, ml ou un.");
        }

        foreach (var r in request.Recipes)
        {
            if (string.IsNullOrWhiteSpace(r.Name))
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("Todas as receitas precisam ter nome preenchido.");
            if (r.Yield < 1m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"A receita '{r.Name}' precisa ter rendimento maior ou igual a 1.");
            if (r.FixedCostsPercentage < 0m || r.VariableCostsPercentage < 0m || r.ProfitPercentage < 0m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"Os percentuais de custo e lucro da receita '{r.Name}' não podem ser negativos.");
            if (r.CardFeePercentage < 0m || r.CardFeePercentage >= 100m || r.PlatformFeePercentage < 0m || r.PlatformFeePercentage >= 100m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error($"As taxas de cartão/plataforma da receita '{r.Name}' devem estar entre 0% e 99,99%.");
        }

        if (request.GlobalSettings != null)
        {
            var gs = request.GlobalSettings;
            if (gs.CompanyProfitPercentage < 0m || gs.SalaryProfitPercentage < 0m ||
                Math.Abs(gs.CompanyProfitPercentage + gs.SalaryProfitPercentage - 100m) >= 0.01m)
            {
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("A soma de Lucro Empresa (%) e Lucro Salário (%) deve ser exatamente 100%.");
            }
            if (gs.DefaultYield.HasValue && gs.DefaultYield.Value < 1m)
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("O rendimento padrão deve ser maior ou igual a 1.");
            if ((gs.DefaultCardFeePercentage.HasValue && (gs.DefaultCardFeePercentage.Value < 0m || gs.DefaultCardFeePercentage.Value >= 100m)) ||
                (gs.DefaultPlatformFeePercentage.HasValue && (gs.DefaultPlatformFeePercentage.Value < 0m || gs.DefaultPlatformFeePercentage.Value >= 100m)))
            {
                return ResultsData<ConfirmSpreadsheetImportResultDto>.Error("As taxas padrão de cartão/plataforma devem estar entre 0% e 99,99%.");
            }
        }

        var ownerId = _currentUser.AccountId;
        var summary = new ConfirmSpreadsheetImportResultDto();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existingProducts = await _context.Products
                .Where(p => p.OwnerId == ownerId)
                .ToListAsync(cancellationToken);

            var productsByKey = new Dictionary<string, Product>(StringComparer.Ordinal);
            foreach (var prod in existingProducts)
            {
                var key = SpreadsheetTextNormalizer.NormalizeKey(prod.Name);
                if (!string.IsNullOrEmpty(key) && !productsByKey.ContainsKey(key))
                    productsByKey[key] = prod;
            }

            var productsToRecordHistory = new List<Product>();
            var existingProductIdsWithHistory = await _context.PriceHistories
                .AsNoTracking()
                .Where(ph => ph.Product.OwnerId == ownerId)
                .Select(ph => ph.ProductId)
                .Distinct()
                .ToHashSetAsync(cancellationToken);

            var seenImportProductKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in request.Products)
            {
                var trimmedName = item.Name.Trim();
                var key = SpreadsheetTextNormalizer.NormalizeKey(trimmedName);
                if (string.IsNullOrEmpty(key) || !seenImportProductKeys.Add(key))
                {
                    summary.ProductsSkipped++;
                    continue;
                }

                var packageQty = Math.Max(1, (int)Math.Round(item.PackageQuantity, MidpointRounding.AwayFromZero));
                var price = Math.Round(item.Price, 2);
                var unit = string.IsNullOrWhiteSpace(item.Unit) ? "g" : item.Unit.Trim().ToLowerInvariant();
                var unitWeightGrams = unit == "un" && item.UnitWeightGrams is > 0
                    ? Math.Round(item.UnitWeightGrams.Value, 2)
                    : (decimal?)null;
                var supplier = string.IsNullOrWhiteSpace(item.Supplier) ? null : item.Supplier.Trim();

                if (productsByKey.TryGetValue(key, out var existing))
                {
                    if (productStrategy == "updatePrice")
                    {
                        var priceChanged = existing.Price != price;
                        existing.Price = price;
                        existing.PackageQuantity = packageQty;
                        existing.Unit = unit;
                        if (unit != "un")
                            existing.UnitWeightGrams = null;
                        else if (unitWeightGrams.HasValue)
                            existing.UnitWeightGrams = unitWeightGrams;
                        if (supplier != null)
                            existing.Supplier = supplier;
                        summary.ProductsUpdated++;

                        if (priceChanged || !existingProductIdsWithHistory.Contains(existing.Id))
                        {
                            productsToRecordHistory.Add(existing);
                        }
                    }
                    else
                    {
                        summary.ProductsSkipped++;
                    }
                }
                else
                {
                    var created = new Product
                    {
                        OwnerId = ownerId,
                        Name = trimmedName,
                        PackageQuantity = packageQty,
                        Price = price,
                        Unit = unit,
                        UnitWeightGrams = unitWeightGrams,
                        Supplier = supplier,
                    };
                    _context.Products.Add(created);
                    productsByKey[key] = created;
                    productsToRecordHistory.Add(created);
                    summary.ProductsCreated++;
                }
            }

            if (summary.ProductsCreated > 0 || summary.ProductsUpdated > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
            }

            if (productsToRecordHistory.Count > 0)
            {
                var importedAt = DateTime.UtcNow;
                foreach (var prod in productsToRecordHistory)
                {
                    _context.PriceHistories.Add(new PriceHistory
                    {
                        ProductId = prod.Id,
                        Price = prod.Price,
                        PurchaseDate = importedAt,
                        Supplier = string.IsNullOrWhiteSpace(prod.Supplier) ? "Importação de planilha" : prod.Supplier.Trim(),
                    });
                }
                await _context.SaveChangesAsync(cancellationToken);
            }

            var existingRecipeNames = await _context.Recipes
                .AsNoTracking()
                .Where(r => r.OwnerId == ownerId)
                .Select(r => r.Name)
                .ToListAsync(cancellationToken);

            var usedRecipeKeys = new HashSet<string>(
                existingRecipeNames.Select(SpreadsheetTextNormalizer.NormalizeKey).Where(k => !string.IsNullOrEmpty(k)),
                StringComparer.Ordinal);

            foreach (var recipeDto in request.Recipes)
            {
                var recipeName = recipeDto.Name.Trim();
                var recipeKey = SpreadsheetTextNormalizer.NormalizeKey(recipeName);

                if (usedRecipeKeys.Contains(recipeKey))
                {
                    if (recipeStrategy == "skip")
                    {
                        summary.RecipesSkipped++;
                        continue;
                    }

                    recipeName = BuildUniqueCopyName(recipeName, usedRecipeKeys);
                    recipeKey = SpreadsheetTextNormalizer.NormalizeKey(recipeName);
                }

                usedRecipeKeys.Add(recipeKey);

                // Aggregate repeated ingredients in the same recipe (e.g. Planilha 2025)
                var aggregatedQuantities = new Dictionary<int, (Product Product, decimal Qty)>();
                foreach (var ing in recipeDto.Ingredients)
                {
                    if (ing.QuantityUsed <= 0m) continue;
                    var ingKey = SpreadsheetTextNormalizer.NormalizeKey(ing.ProductName);
                    if (string.IsNullOrEmpty(ingKey)) continue;

                    if (!productsByKey.TryGetValue(ingKey, out var product))
                    {
                        summary.Warnings.Add($"Receita '{recipeName}': insumo '{ing.ProductName.Trim()}' não encontrado e foi ignorado.");
                        continue;
                    }

                    if (aggregatedQuantities.TryGetValue(product.Id, out var current))
                        aggregatedQuantities[product.Id] = (product, current.Qty + ing.QuantityUsed);
                    else
                        aggregatedQuantities[product.Id] = (product, ing.QuantityUsed);
                }

                var recipeProducts = new List<RecipeProduct>();
                decimal ingredientsCost = 0m;
                decimal finalWeightGrams = 0m;

                foreach (var (_, entry) in aggregatedQuantities)
                {
                    var prod = entry.Product;
                    var qty = entry.Qty;

                    recipeProducts.Add(new RecipeProduct
                    {
                        ProductId = prod.Id,
                        Quantity = qty,
                    });

                    if (prod.PackageQuantity > 0)
                        ingredientsCost += (prod.Price / prod.PackageQuantity) * qty;

                    finalWeightGrams += (prod.Unit ?? "g").Trim().ToLowerInvariant() switch
                    {
                        "g" => qty,
                        "kg" => qty * 1000m,
                        "ml" => qty,
                        "l" => qty * 1000m,
                        "un" => prod.UnitWeightGrams is > 0 ? qty * prod.UnitWeightGrams.Value : 0m,
                        _ => 0m,
                    };
                }

                var roundedCost = Math.Round(ingredientsCost, 2);
                var roundedWeight = Math.Round(finalWeightGrams, 2);
                var safeYield = recipeDto.Yield > 0m ? recipeDto.Yield : 1m;
                var costWithTaxes = roundedCost * (1m + (recipeDto.FixedCostsPercentage + recipeDto.VariableCostsPercentage) / 100m);
                var unitBaseSale = (costWithTaxes * (1m + recipeDto.ProfitPercentage / 100m)) / safeYield;
                var directDenom = 1m - recipeDto.CardFeePercentage / 100m;
                var platformDenom = 1m - recipeDto.PlatformFeePercentage / 100m;

                var suggestedDirect = directDenom > 0m ? Math.Round(unitBaseSale / directDenom, 2) : 0m;
                var suggestedPlatform = platformDenom > 0m ? Math.Round(unitBaseSale / platformDenom, 2) : 0m;

                var recipeEntity = new Recipe
                {
                    OwnerId = ownerId,
                    Name = recipeName,
                    Description = string.IsNullOrWhiteSpace(recipeDto.Description) ? null : recipeDto.Description.Trim(),
                    Category = string.IsNullOrWhiteSpace(recipeDto.Category) ? null : recipeDto.Category.Trim(),
                    Cost = roundedCost,
                    FinalWeight = roundedWeight,
                    Yield = safeYield,
                    FixedCostsPercentage = recipeDto.FixedCostsPercentage,
                    VariableCostsPercentage = recipeDto.VariableCostsPercentage,
                    ProfitPercentage = recipeDto.ProfitPercentage,
                    CardFeePercentage = recipeDto.CardFeePercentage,
                    PlatformFeePercentage = recipeDto.PlatformFeePercentage,
                    SuggestedPrice = suggestedDirect,
                    SuggestedPlatformPrice = suggestedPlatform,
                    FinalPrice = suggestedDirect,
                    ShowInCatalog = recipeDto.ShowInCatalog,
                    RecipeProducts = recipeProducts,
                    PriceHistories = new List<RecipePriceHistory>
                    {
                        new RecipePriceHistory
                        {
                            Cost = roundedCost,
                            SuggestedPrice = suggestedDirect,
                            SuggestedPlatformPrice = suggestedPlatform,
                            RecordedAt = DateTime.UtcNow,
                            Reason = "Importação de planilha"
                        }
                    }
                };

                _context.Recipes.Add(recipeEntity);
                summary.RecipesCreated++;
            }

            if (request.GlobalSettings != null)
            {
                var gsInput = request.GlobalSettings;
                var settings = await _context.GlobalSettings
                    .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);

                if (settings == null)
                {
                    settings = new GlobalSettings
                    {
                        OwnerId = ownerId,
                        DefaultProfitPercentage = gsInput.DefaultProfitPercentage ?? 100m,
                        DefaultYield = gsInput.DefaultYield ?? 1m,
                        DefaultCardFeePercentage = gsInput.DefaultCardFeePercentage ?? 2m,
                        DefaultPlatformFeePercentage = gsInput.DefaultPlatformFeePercentage ?? 12m,
                        CompanyProfitPercentage = gsInput.CompanyProfitPercentage,
                        SalaryProfitPercentage = gsInput.SalaryProfitPercentage,
                        LastUpdated = DateTime.UtcNow,
                    };
                    _context.GlobalSettings.Add(settings);
                }
                else
                {
                    settings.CompanyProfitPercentage = gsInput.CompanyProfitPercentage;
                    settings.SalaryProfitPercentage = gsInput.SalaryProfitPercentage;
                    if (gsInput.DefaultProfitPercentage.HasValue)
                        settings.DefaultProfitPercentage = gsInput.DefaultProfitPercentage.Value;
                    if (gsInput.DefaultYield.HasValue)
                        settings.DefaultYield = gsInput.DefaultYield.Value;
                    if (gsInput.DefaultCardFeePercentage.HasValue)
                        settings.DefaultCardFeePercentage = gsInput.DefaultCardFeePercentage.Value;
                    if (gsInput.DefaultPlatformFeePercentage.HasValue)
                        settings.DefaultPlatformFeePercentage = gsInput.DefaultPlatformFeePercentage.Value;
                    settings.LastUpdated = DateTime.UtcNow;
                }

                summary.GlobalSettingsUpdated = true;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new ResultsData<ConfirmSpreadsheetImportResultDto>(
                summary,
                true,
                "Importação concluída com sucesso!");
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static string BuildUniqueCopyName(string baseName, HashSet<string> usedKeys)
    {
        var candidate = $"{baseName} (Importada)";
        var counter = 2;
        while (usedKeys.Contains(SpreadsheetTextNormalizer.NormalizeKey(candidate)))
        {
            candidate = $"{baseName} (Importada {counter})";
            counter++;
        }
        return candidate;
    }
}
