using Domain.Entities;
using Domain.Repository;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class ProductRepository : IProductRepository
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public ProductRepository(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<Product>> GetAllProducts(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Products
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetProductById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId, cancellationToken);
    }

    public async Task<int> CreateProduct(Product product, CancellationToken cancellationToken)
    {
        product.OwnerId = _currentUser.AccountId;
        product.Unit = string.IsNullOrWhiteSpace(product.Unit) ? "g" : product.Unit.Trim().ToLowerInvariant();
        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        _context.PriceHistories.Add(new PriceHistory
        {
            ProductId = product.Id,
            Price = product.Price,
            PurchaseDate = DateTime.UtcNow,
            Supplier = string.IsNullOrWhiteSpace(product.Supplier) ? "Fornecedor padrão" : product.Supplier.Trim()
        });
        await _context.SaveChangesAsync(cancellationToken);

        return product.Id;
    }

    public async Task<bool> UpdateProduct(Product product, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == product.Id && p.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        var normalizedUnit = string.IsNullOrWhiteSpace(product.Unit) ? "g" : product.Unit.Trim().ToLowerInvariant();
        var normalizedUnitWeight = normalizedUnit == "un" && product.UnitWeightGrams is > 0
            ? Math.Round(product.UnitWeightGrams.Value, 2)
            : (decimal?)null;

        var priceChanged = existing.Price != product.Price;
        var costChanged = priceChanged || existing.PackageQuantity != product.PackageQuantity;
        var weightChanged = !string.Equals(existing.Unit, normalizedUnit, StringComparison.OrdinalIgnoreCase)
            || existing.UnitWeightGrams != normalizedUnitWeight;

        existing.Name = product.Name;
        existing.PackageQuantity = product.PackageQuantity;
        existing.Price = product.Price;
        existing.Supplier = product.Supplier;
        existing.Unit = normalizedUnit;
        existing.UnitWeightGrams = normalizedUnitWeight;

        if (priceChanged)
        {
            _context.PriceHistories.Add(new PriceHistory
            {
                ProductId = existing.Id,
                Price = existing.Price,
                PurchaseDate = DateTime.UtcNow,
                Supplier = string.IsNullOrWhiteSpace(existing.Supplier) ? "Fornecedor padrão" : existing.Supplier.Trim()
            });
        }

        if (costChanged || weightChanged)
        {
            await RecalculateAffectedRecipes(existing.Id, existing.Name, ownerId, costChanged, weightChanged, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId, cancellationToken);
        if (product == null) return false;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> IsProductUsedInRecipes(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.RecipeProducts
            .AnyAsync(rp => rp.ProductId == id && rp.Recipe.OwnerId == ownerId, cancellationToken);
    }

    public async Task<int> CountLinkedRecipes(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.RecipeProducts
            .Where(rp => rp.ProductId == id && rp.Recipe.OwnerId == ownerId)
            .Select(rp => rp.RecipeId)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    public async Task<List<PriceHistory>> GetPriceHistory(int productId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var history = await _context.PriceHistories
            .Where(ph => ph.ProductId == productId && ph.Product.OwnerId == ownerId)
            .OrderBy(ph => ph.PurchaseDate)
            .ToListAsync(cancellationToken);

        if (history.Count == 0)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.OwnerId == ownerId, cancellationToken);

            if (product != null)
            {
                var initialEntry = new PriceHistory
                {
                    ProductId = product.Id,
                    Price = product.Price,
                    PurchaseDate = DateTime.UtcNow,
                    Supplier = string.IsNullOrWhiteSpace(product.Supplier) ? "Cadastro inicial" : product.Supplier.Trim()
                };
                _context.PriceHistories.Add(initialEntry);
                await _context.SaveChangesAsync(cancellationToken);
                history.Add(initialEntry);
            }
        }

        return history;
    }

    public async Task<bool> AddPurchase(int productId, decimal price, string supplier, DateTime purchaseDate, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId && p.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        var cleanSupplier = string.IsNullOrWhiteSpace(supplier) ? (existing.Supplier ?? "Fornecedor padrão") : supplier.Trim();

        _context.PriceHistories.Add(new PriceHistory
        {
            ProductId = productId,
            Price = price,
            PurchaseDate = purchaseDate,
            Supplier = cleanSupplier
        });

        var priceChanged = existing.Price != price;
        existing.Price = price;
        existing.Supplier = cleanSupplier;

        if (priceChanged)
        {
            await RecalculateAffectedRecipes(existing.Id, existing.Name, ownerId, recalculateCost: true, recalculateWeight: false, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RecalculateAffectedRecipes(
        int productId,
        string productName,
        int ownerId,
        bool recalculateCost,
        bool recalculateWeight,
        CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);
        var autoRecalcCost = recalculateCost && settings != null && settings.AutoRecalculateRecipeCost;
        if (!autoRecalcCost && !recalculateWeight) return;

        var directIds = await _context.Recipes
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId && r.RecipeProducts.Any(rp => rp.ProductId == productId))
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        if (directIds.Count == 0) return;

        var allEdges = await _context.RecipeSubRecipes
            .AsNoTracking()
            .Where(sr => sr.ParentRecipe.OwnerId == ownerId)
            .Select(sr => new { sr.ParentRecipeId, sr.SubRecipeId })
            .ToListAsync(cancellationToken);

        var orderedIds = RecipeHierarchyHelper.GetAffectedRecipesBottomUp(
            directIds,
            allEdges.Select(e => (e.ParentRecipeId, e.SubRecipeId)).ToList());

        var recipesById = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Include(r => r.SubRecipes)
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        foreach (var recipeId in orderedIds)
        {
            if (!recipesById.TryGetValue(recipeId, out var recipe)) continue;

            if (recalculateWeight)
            {
                var directWeight = recipe.RecipeProducts.Sum(rp =>
                {
                    if (rp.Quantity <= 0 || rp.Product == null) return 0m;
                    var unit = (rp.Product.Unit ?? "g").Trim().ToLowerInvariant();
                    return unit switch
                    {
                        "g" => rp.Quantity,
                        "kg" => rp.Quantity * 1000m,
                        "ml" => rp.Quantity,
                        "l" => rp.Quantity * 1000m,
                        "un" => rp.Product.UnitWeightGrams is > 0 ? rp.Quantity * rp.Product.UnitWeightGrams.Value : 0m,
                        _ => 0m,
                    };
                });
                var subWeight = recipe.SubRecipes.Sum(sr =>
                    recipesById.TryGetValue(sr.SubRecipeId, out var sub) ? sub.FinalWeight * sr.Factor : 0m);
                recipe.FinalWeight = Math.Round(directWeight + subWeight, 2);
            }

            if (autoRecalcCost)
            {
                var previousCost = recipe.Cost;
                var previousSuggested = recipe.SuggestedPrice;
                var previousPlatform = recipe.SuggestedPlatformPrice;

                var directCost = recipe.RecipeProducts.Sum(rp =>
                    rp.Product != null && rp.Product.PackageQuantity > 0
                        ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                        : 0m);
                var subCost = recipe.SubRecipes.Sum(sr =>
                    recipesById.TryGetValue(sr.SubRecipeId, out var sub) ? sub.Cost * sr.Factor : 0m);
                var newBaseCost = Math.Round(directCost + subCost, 2);

                recipe.Cost = newBaseCost;
                var costWithTaxes = newBaseCost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
                var safeYield = recipe.Yield > 0 ? recipe.Yield : 1m;
                var unitBaseSale = (costWithTaxes * (1m + recipe.ProfitPercentage / 100m)) / safeYield;
                var directDenom = 1m - recipe.CardFeePercentage / 100m;
                var platformDenom = 1m - recipe.PlatformFeePercentage / 100m;
                recipe.SuggestedPrice = directDenom > 0 ? Math.Round(unitBaseSale / directDenom, 2) : 0m;
                recipe.SuggestedPlatformPrice = platformDenom > 0 ? Math.Round(unitBaseSale / platformDenom, 2) : 0m;
                if (recipe.FinalPrice <= 0m || Math.Abs(recipe.FinalPrice - previousSuggested) < 0.01m)
                {
                    recipe.FinalPrice = recipe.SuggestedPrice;
                }

                if (recipe.Cost != previousCost
                    || recipe.SuggestedPrice != previousSuggested
                    || recipe.SuggestedPlatformPrice != previousPlatform)
                {
                    _context.RecipePriceHistories.Add(new RecipePriceHistory
                    {
                        RecipeId = recipe.Id,
                        Cost = recipe.Cost,
                        SuggestedPrice = recipe.SuggestedPrice,
                        SuggestedPlatformPrice = recipe.SuggestedPlatformPrice,
                        RecordedAt = DateTime.UtcNow,
                        Reason = $"Reajuste de {productName}"
                    });
                }
            }
        }
    }
}
