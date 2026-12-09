using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class RecipeRepository : IRecipeRepository
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IImageStorageService _imageStorage;

    public RecipeRepository(
        DataContext context,
        ICurrentUserService currentUser,
        IImageStorageService imageStorage)
    {
        _context = context;
        _currentUser = currentUser;
        _imageStorage = imageStorage;
    }

    public async Task<List<RecipeDto>> GetAllRecipes(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;

        var recipes = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.Images)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Include(r => r.SubRecipes)
            .ThenInclude(sr => sr.SubRecipe)
            .ToListAsync(cancellationToken);

        var recipesById = recipes.ToDictionary(r => r.Id);

        var salesByRecipe = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.OwnerId == ownerId && oi.Order.Status != StatusOrderEnum.Cancelled)
            .GroupBy(oi => oi.RecipeId)
            .Select(g => new { RecipeId = g.Key, TotalSold = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.RecipeId, x => x.TotalSold, cancellationToken);

        return recipes.Select(r => MapToDto(r, salesByRecipe.GetValueOrDefault(r.Id, 0), recipesById)).ToList();
    }

    public async Task<RecipeDto?> GetRecipeById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;

        var recipes = await _context.Recipes
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.Images)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Include(r => r.SubRecipes)
            .ThenInclude(sr => sr.SubRecipe)
            .ToListAsync(cancellationToken);

        var recipesById = recipes.ToDictionary(r => r.Id);
        if (!recipesById.TryGetValue(id, out var recipe)) return null;

        var totalSold = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.RecipeId == id
                         && oi.Order.OwnerId == ownerId
                         && oi.Order.Status != StatusOrderEnum.Cancelled)
            .SumAsync(oi => (int?)oi.Quantity, cancellationToken) ?? 0;

        return MapToDto(recipe, totalSold, recipesById);
    }

    public async Task<int> CreateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        recipe.OwnerId = ownerId;
        recipe.Yield = recipe.Yield > 0 ? recipe.Yield : 1m;
        if (recipe.ProfitPercentage < 0) recipe.ProfitPercentage = 0m;

        decimal directCost = 0m;
        decimal directWeight = 0m;
        if (recipe.RecipeProducts.Count > 0)
        {
            var requestedIds = recipe.RecipeProducts.Select(rp => rp.ProductId).Distinct().ToList();
            var ownedProducts = await _context.Products
                .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            recipe.RecipeProducts = recipe.RecipeProducts
                .Where(rp => ownedProducts.ContainsKey(rp.ProductId))
                .ToList();

            directWeight = CalculateApproximateWeightGrams(recipe.RecipeProducts, ownedProducts);
            directCost = recipe.RecipeProducts.Sum(rp =>
                ownedProducts.TryGetValue(rp.ProductId, out var prod) && prod.PackageQuantity > 0
                    ? (prod.Price / prod.PackageQuantity) * rp.Quantity
                    : 0m);
        }

        decimal subCost = 0m;
        decimal subWeight = 0m;
        if (recipe.SubRecipes.Count > 0)
        {
            var requestedSubIds = recipe.SubRecipes.Select(sr => sr.SubRecipeId).Distinct().ToList();
            var ownedSubs = await _context.Recipes
                .AsNoTracking()
                .Where(r => r.OwnerId == ownerId && requestedSubIds.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id, cancellationToken);

            recipe.SubRecipes = recipe.SubRecipes
                .Where(sr => ownedSubs.ContainsKey(sr.SubRecipeId) && sr.Factor > 0)
                .ToList();

            foreach (var sr in recipe.SubRecipes)
            {
                var sub = ownedSubs[sr.SubRecipeId];
                subCost += sub.Cost * sr.Factor;
                subWeight += sub.FinalWeight * sr.Factor;
            }
        }

        recipe.FinalWeight = Math.Round(directWeight + subWeight, 2);
        if (recipe.RecipeProducts.Count > 0 || recipe.SubRecipes.Count > 0)
        {
            recipe.Cost = Math.Round(directCost + subCost, 2);
        }

        RecalculateSuggestedPrices(recipe);

        recipe.PriceHistories.Add(new RecipePriceHistory
        {
            Cost = recipe.Cost,
            SuggestedPrice = recipe.SuggestedPrice,
            SuggestedPlatformPrice = recipe.SuggestedPlatformPrice,
            RecordedAt = DateTime.UtcNow,
            Reason = "Cadastro inicial"
        });

        _context.Recipes.Add(recipe);
        await _context.SaveChangesAsync(cancellationToken);
        return recipe.Id;
    }

    public async Task<bool> UpdateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Recipes
            .Include(r => r.Images)
            .Include(r => r.RecipeProducts)
            .Include(r => r.SubRecipes)
            .FirstOrDefaultAsync(r => r.Id == recipe.Id && r.OwnerId == ownerId, cancellationToken);

        if (existing == null) return false;

        var oldPublicIds = existing.Images
            .Select(i => i.PublicId)
            .Append(existing.ImagePublicId ?? string.Empty)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var newImages = recipe.Images
            .Where(i => !string.IsNullOrWhiteSpace(i.Url))
            .OrderBy(i => i.SortOrder)
            .Select((img, index) => new RecipeImage
            {
                RecipeId = existing.Id,
                Url = img.Url.Trim(),
                PublicId = img.PublicId?.Trim() ?? string.Empty,
                SortOrder = index,
                CreatedAt = DateTime.UtcNow
            })
            .ToList();

        var newPublicIds = newImages
            .Select(i => i.PublicId)
            .Append(recipe.ImagePublicId ?? string.Empty)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        var removedPublicIds = oldPublicIds
            .Where(id => !newPublicIds.Contains(id))
            .ToList();

        var cover = newImages.FirstOrDefault();

        var previousCost = existing.Cost;
        var previousWeight = existing.FinalWeight;
        var previousSuggested = existing.SuggestedPrice;
        var previousPlatform = existing.SuggestedPlatformPrice;

        existing.Name = recipe.Name;
        existing.Cost = recipe.Cost;
        existing.Description = recipe.Description;
        existing.Category = recipe.Category;
        existing.IsFeatured = recipe.IsFeatured;
        existing.ImageUrl = cover?.Url ?? recipe.ImageUrl;
        existing.ImagePublicId = !string.IsNullOrWhiteSpace(cover?.PublicId)
            ? cover.PublicId
            : recipe.ImagePublicId;
        existing.ShowInCatalog = recipe.ShowInCatalog;
        existing.IsSubRecipe = recipe.IsSubRecipe;
        existing.FixedCostsPercentage = recipe.FixedCostsPercentage;
        existing.VariableCostsPercentage = recipe.VariableCostsPercentage;
        existing.ProfitPercentage = recipe.ProfitPercentage < 0 ? 0m : recipe.ProfitPercentage;
        existing.Yield = recipe.Yield > 0 ? recipe.Yield : 1m;
        existing.CardFeePercentage = recipe.CardFeePercentage;
        existing.PlatformFeePercentage = recipe.PlatformFeePercentage;
        existing.FinalPrice = recipe.FinalPrice;

        _context.RecipeImages.RemoveRange(existing.Images);
        existing.Images = newImages;

        var requestedIds = recipe.RecipeProducts.Select(rp => rp.ProductId).Distinct().ToList();
        var ownedProducts = requestedIds.Count > 0
            ? await _context.Products
                .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken)
            : new Dictionary<int, Product>();

        _context.RecipeProducts.RemoveRange(existing.RecipeProducts);
        existing.RecipeProducts = recipe.RecipeProducts
            .Where(rp => ownedProducts.ContainsKey(rp.ProductId))
            .Select(rp => new RecipeProduct
            {
                RecipeId = existing.Id,
                ProductId = rp.ProductId,
                Quantity = rp.Quantity
            }).ToList();

        _context.RecipeSubRecipes.RemoveRange(existing.SubRecipes);
        var requestedSubIds = recipe.SubRecipes.Select(sr => sr.SubRecipeId).Distinct().ToList();
        var ownedSubs = requestedSubIds.Count > 0
            ? await _context.Recipes
                .AsNoTracking()
                .Where(r => r.OwnerId == ownerId && requestedSubIds.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id, cancellationToken)
            : new Dictionary<int, Recipe>();

        existing.SubRecipes = recipe.SubRecipes
            .Where(sr => ownedSubs.ContainsKey(sr.SubRecipeId) && sr.Factor > 0)
            .Select((sr, idx) => new RecipeSubRecipe
            {
                ParentRecipeId = existing.Id,
                SubRecipeId = sr.SubRecipeId,
                Factor = sr.Factor,
                SortOrder = idx
            }).ToList();

        var directWeight = CalculateApproximateWeightGrams(existing.RecipeProducts, ownedProducts);
        var directCost = existing.RecipeProducts.Sum(rp =>
            ownedProducts.TryGetValue(rp.ProductId, out var prod) && prod.PackageQuantity > 0
                ? (prod.Price / prod.PackageQuantity) * rp.Quantity
                : 0m);
        var subWeight = existing.SubRecipes.Sum(sr => ownedSubs[sr.SubRecipeId].FinalWeight * sr.Factor);
        var subCost = existing.SubRecipes.Sum(sr => ownedSubs[sr.SubRecipeId].Cost * sr.Factor);

        existing.FinalWeight = Math.Round(directWeight + subWeight, 2);
        if (existing.RecipeProducts.Count > 0 || existing.SubRecipes.Count > 0)
        {
            existing.Cost = Math.Round(directCost + subCost, 2);
        }
        RecalculateSuggestedPrices(existing);

        if (existing.Cost != previousCost
            || existing.SuggestedPrice != previousSuggested
            || existing.SuggestedPlatformPrice != previousPlatform)
        {
            _context.RecipePriceHistories.Add(new RecipePriceHistory
            {
                RecipeId = existing.Id,
                Cost = existing.Cost,
                SuggestedPrice = existing.SuggestedPrice,
                SuggestedPlatformPrice = existing.SuggestedPlatformPrice,
                RecordedAt = DateTime.UtcNow,
                Reason = "Edição da ficha técnica"
            });
        }

        await _context.SaveChangesAsync(cancellationToken);

        if (existing.Cost != previousCost
            || existing.FinalWeight != previousWeight
            || existing.SuggestedPrice != previousSuggested
            || existing.SuggestedPlatformPrice != previousPlatform)
        {
            await PropagateParentRecalculation(existing.Id, existing.Name, ownerId, cancellationToken);
        }

        foreach (var publicId in removedPublicIds)
        {
            await _imageStorage.DeleteImageAsync(publicId, cancellationToken);
        }

        return true;
    }

    public async Task<bool> UpdateCatalogVisibility(int id, bool showInCatalog, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var recipe = await _context.Recipes
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == ownerId, cancellationToken);
        if (recipe == null) return false;

        recipe.ShowInCatalog = showInCatalog;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<List<string>> GetParentRecipeNamesUsingSubRecipe(int subRecipeId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.RecipeSubRecipes
            .AsNoTracking()
            .Where(sr => sr.SubRecipeId == subRecipeId && sr.ParentRecipe.OwnerId == ownerId)
            .Select(sr => sr.ParentRecipe.Name)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool IsValid, string? Error)> ValidateSubRecipes(
        int? parentRecipeId,
        IReadOnlyList<(int SubRecipeId, decimal Factor)> subRecipes,
        CancellationToken cancellationToken)
    {
        if (subRecipes.Count == 0)
            return (true, null);

        if (subRecipes.Any(s => s.Factor <= 0 || s.Factor > 1_000_000m))
            return (false, "O fator da sub-receita deve ser maior que zero e menor ou igual a 1.000.000.");

        if (parentRecipeId.HasValue && subRecipes.Any(s => s.SubRecipeId == parentRecipeId.Value))
            return (false, "Uma receita não pode conter a si mesma como sub-receita.");

        var ownerId = _currentUser.AccountId;
        var candidateIds = subRecipes.Select(s => s.SubRecipeId).Distinct().ToList();

        var ownedCandidates = await _context.Recipes
            .AsNoTracking()
            .Where(r => r.OwnerId == ownerId && candidateIds.Contains(r.Id))
            .Select(r => new { r.Id, r.Name, r.IsSubRecipe })
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        if (ownedCandidates.Count != candidateIds.Count)
            return (false, "Uma ou mais sub-receitas selecionadas não foram encontradas.");

        if (parentRecipeId.HasValue)
        {
            var allEdges = await _context.RecipeSubRecipes
                .AsNoTracking()
                .Where(sr => sr.ParentRecipe.OwnerId == ownerId)
                .Select(sr => new { sr.ParentRecipeId, sr.SubRecipeId })
                .ToListAsync(cancellationToken);

            var childrenByParent = new Dictionary<int, List<int>>();
            foreach (var edge in allEdges)
            {
                if (edge.ParentRecipeId == parentRecipeId.Value) continue;
                if (!childrenByParent.TryGetValue(edge.ParentRecipeId, out var list))
                {
                    list = new List<int>();
                    childrenByParent[edge.ParentRecipeId] = list;
                }
                list.Add(edge.SubRecipeId);
            }

            foreach (var candidateId in candidateIds)
            {
                if (RecipeHierarchyHelper.WouldCreateCycle(parentRecipeId.Value, candidateId, childrenByParent))
                {
                    return (false, $"Dependência circular detectada: '{ownedCandidates[candidateId].Name}' já depende desta receita.");
                }
            }
        }

        var existingSubIds = parentRecipeId.HasValue
            ? (await _context.RecipeSubRecipes
                .AsNoTracking()
                .Where(sr => sr.ParentRecipeId == parentRecipeId.Value)
                .Select(sr => sr.SubRecipeId)
                .ToListAsync(cancellationToken)).ToHashSet()
            : new HashSet<int>();

        foreach (var candidateId in candidateIds)
        {
            if (!existingSubIds.Contains(candidateId) && !ownedCandidates[candidateId].IsSubRecipe)
            {
                return (false, $"A receita '{ownedCandidates[candidateId].Name}' não está habilitada como sub-receita.");
            }
        }

        return (true, null);
    }

    private async Task PropagateParentRecalculation(
        int rootSubRecipeId,
        string triggerRecipeName,
        int ownerId,
        CancellationToken cancellationToken)
    {
        var allEdges = await _context.RecipeSubRecipes
            .AsNoTracking()
            .Where(sr => sr.ParentRecipe.OwnerId == ownerId)
            .Select(sr => new { sr.ParentRecipeId, sr.SubRecipeId })
            .ToListAsync(cancellationToken);

        var edges = allEdges.Select(e => (e.ParentRecipeId, e.SubRecipeId)).ToList();
        var orderedIds = RecipeHierarchyHelper.GetAffectedRecipesBottomUp(new[] { rootSubRecipeId }, edges)
            .Where(id => id != rootSubRecipeId)
            .ToList();

        if (orderedIds.Count == 0) return;

        var allAffected = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Include(r => r.SubRecipes)
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        var anyChanged = false;
        foreach (var recipeId in orderedIds)
        {
            if (!allAffected.TryGetValue(recipeId, out var parent)) continue;

            var prevCost = parent.Cost;
            var prevSuggested = parent.SuggestedPrice;
            var prevPlatform = parent.SuggestedPlatformPrice;

            var directWeight = parent.RecipeProducts.Sum(rp =>
            {
                if (rp.Quantity <= 0 || rp.Product == null) return 0m;
                return (rp.Product.Unit ?? "g").Trim().ToLowerInvariant() switch
                {
                    "g" or "ml" => rp.Quantity,
                    "kg" or "l" => rp.Quantity * 1000m,
                    "un" => rp.Product.UnitWeightGrams is > 0 ? rp.Quantity * rp.Product.UnitWeightGrams.Value : 0m,
                    _ => 0m
                };
            });
            var directCost = parent.RecipeProducts.Sum(rp =>
                rp.Product != null && rp.Product.PackageQuantity > 0
                    ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                    : 0m);

            decimal subWeight = 0m;
            decimal subCost = 0m;
            foreach (var sr in parent.SubRecipes)
            {
                if (allAffected.TryGetValue(sr.SubRecipeId, out var sub))
                {
                    subWeight += sub.FinalWeight * sr.Factor;
                    subCost += sub.Cost * sr.Factor;
                }
            }

            parent.FinalWeight = Math.Round(directWeight + subWeight, 2);
            parent.Cost = Math.Round(directCost + subCost, 2);
            RecalculateSuggestedPrices(parent);
            if (parent.FinalPrice <= 0m || Math.Abs(parent.FinalPrice - prevSuggested) < 0.01m)
            {
                parent.FinalPrice = parent.SuggestedPrice;
            }

            if (parent.Cost != prevCost
                || parent.SuggestedPrice != prevSuggested
                || parent.SuggestedPlatformPrice != prevPlatform)
            {
                anyChanged = true;
                _context.RecipePriceHistories.Add(new RecipePriceHistory
                {
                    RecipeId = parent.Id,
                    Cost = parent.Cost,
                    SuggestedPrice = parent.SuggestedPrice,
                    SuggestedPlatformPrice = parent.SuggestedPlatformPrice,
                    RecordedAt = DateTime.UtcNow,
                    Reason = $"Reajuste de {triggerRecipeName}"
                });
            }
            else if (parent.FinalWeight != 0m)
            {
                anyChanged = true;
            }
        }

        if (anyChanged)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<int> CountLinkedOrders(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.OwnerId == ownerId && (o.RecipeId == id || o.OrderItems.Any(oi => oi.RecipeId == id)))
            .CountAsync(cancellationToken);
    }

    public async Task<bool> DeleteRecipe(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var recipe = await _context.Recipes
            .Include(r => r.Images)
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == ownerId, cancellationToken);
        if (recipe == null) return false;

        var publicIdsToDelete = recipe.Images
            .Select(i => i.PublicId)
            .Append(recipe.ImagePublicId ?? string.Empty)
            .Where(pid => !string.IsNullOrWhiteSpace(pid))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == ownerId && a.StoreBannerRecipeId == id, cancellationToken);
        if (account != null)
        {
            account.StoreBannerRecipeId = null;
        }

        _context.Recipes.Remove(recipe);
        await _context.SaveChangesAsync(cancellationToken);

        foreach (var publicId in publicIdsToDelete)
        {
            await _imageStorage.DeleteImageAsync(publicId, cancellationToken);
        }

        return true;
    }

    public async Task<List<RecipePriceHistory>?> GetRecipePriceHistory(int recipeId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var recipe = await _context.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == recipeId && r.OwnerId == ownerId, cancellationToken);

        if (recipe == null) return null;

        var history = await _context.RecipePriceHistories
            .AsNoTracking()
            .Where(h => h.RecipeId == recipeId)
            .OrderByDescending(h => h.RecordedAt)
            .ThenByDescending(h => h.Id)
            .ToListAsync(cancellationToken);

        if (history.Count == 0)
        {
            var initialEntry = new RecipePriceHistory
            {
                RecipeId = recipe.Id,
                Cost = recipe.Cost,
                SuggestedPrice = recipe.SuggestedPrice,
                SuggestedPlatformPrice = recipe.SuggestedPlatformPrice,
                RecordedAt = DateTime.UtcNow,
                Reason = "Registro inicial"
            };
            _context.RecipePriceHistories.Add(initialEntry);
            await _context.SaveChangesAsync(cancellationToken);
            history.Add(initialEntry);
        }

        return history;
    }

    private static decimal CalculateApproximateWeightGrams(
        IEnumerable<RecipeProduct> recipeProducts,
        IReadOnlyDictionary<int, Product> productsById)
    {
        decimal totalGrams = 0m;
        foreach (var rp in recipeProducts)
        {
            if (rp.Quantity <= 0) continue;
            if (!productsById.TryGetValue(rp.ProductId, out var product)) continue;

            var unit = (product.Unit ?? "g").Trim().ToLowerInvariant();
            totalGrams += unit switch
            {
                "g" => rp.Quantity,
                "kg" => rp.Quantity * 1000m,
                "ml" => rp.Quantity,
                "l" => rp.Quantity * 1000m,
                "un" => product.UnitWeightGrams is > 0 ? rp.Quantity * product.UnitWeightGrams.Value : 0m,
                _ => 0m
            };
        }

        return Math.Round(totalGrams, 2);
    }

    private static void RecalculateSuggestedPrices(Recipe recipe)
    {
        var costWithTaxes = recipe.Cost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
        var safeYield = recipe.Yield > 0 ? recipe.Yield : 1m;
        var unitBaseSale = (costWithTaxes * (1m + recipe.ProfitPercentage / 100m)) / safeYield;
        var directDenominator = 1m - recipe.CardFeePercentage / 100m;
        var platformDenominator = 1m - recipe.PlatformFeePercentage / 100m;

        recipe.SuggestedPrice = directDenominator > 0 ? Math.Round(unitBaseSale / directDenominator, 2) : 0m;
        recipe.SuggestedPlatformPrice = platformDenominator > 0 ? Math.Round(unitBaseSale / platformDenominator, 2) : 0m;
    }

    private static RecipeDto MapToDto(Recipe r, int totalSold, IReadOnlyDictionary<int, Recipe> recipesById)
    {
        var ingredients = r.RecipeProducts.Select(rp => new RecipeIngredientDto
        {
            ProductId = rp.ProductId,
            ProductName = rp.Product != null ? rp.Product.Name : string.Empty,
            Quantity = rp.Quantity,
            Unit = rp.Product != null ? rp.Product.Unit : "g",
            Cost = rp.Product != null && rp.Product.PackageQuantity > 0
                ? Math.Round((rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity, 2)
                : 0m
        }).ToList();

        var subRecipes = r.SubRecipes
            .OrderBy(sr => sr.SortOrder)
            .Select(sr =>
            {
                var sub = sr.SubRecipe ?? recipesById.GetValueOrDefault(sr.SubRecipeId);
                var unitCost = sub?.Cost ?? 0m;
                var unitWeight = sub?.FinalWeight ?? 0m;
                return new RecipeSubRecipeDto
                {
                    SubRecipeId = sr.SubRecipeId,
                    SubRecipeName = sub?.Name ?? $"Sub-receita #{sr.SubRecipeId}",
                    Factor = sr.Factor,
                    UnitCost = unitCost,
                    Cost = Math.Round(unitCost * sr.Factor, 2),
                    FinalWeight = Math.Round(unitWeight * sr.Factor, 2)
                };
            }).ToList();

        var explodedIngredients = RecipeHierarchyHelper.ExplodeIngredients(r.Id, recipesById);

        var currentDirectCost = r.RecipeProducts.Sum(rp =>
            rp.Product != null && rp.Product.PackageQuantity > 0
                ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                : 0m);
        var currentSubCost = subRecipes.Sum(s => s.Cost);
        var currentIngredientsCost = Math.Round(currentDirectCost + currentSubCost, 2);
        var hasOutdatedCost = (ingredients.Count > 0 || subRecipes.Count > 0) && Math.Abs(currentIngredientsCost - r.Cost) >= 0.01m;

        var safeYield = r.Yield > 0 ? r.Yield : 1m;
        var costWithTaxes = r.Cost * (1m + (r.FixedCostsPercentage + r.VariableCostsPercentage) / 100m);
        var unitBaseSale = (costWithTaxes * (1m + r.ProfitPercentage / 100m)) / safeYield;
        var directDenom = 1m - r.CardFeePercentage / 100m;
        var platformDenom = 1m - r.PlatformFeePercentage / 100m;

        var suggestedDirect = r.SuggestedPrice > 0
            ? r.SuggestedPrice
            : (directDenom > 0 ? Math.Round(unitBaseSale / directDenom, 2) : 0m);

        var suggestedPlatform = r.SuggestedPlatformPrice > 0
            ? r.SuggestedPlatformPrice
            : (platformDenom > 0 ? Math.Round(unitBaseSale / platformDenom, 2) : 0m);

        var activePrice = r.FinalPrice > 0 ? r.FinalPrice : suggestedDirect;
        var unitCost = r.Cost / safeYield;
        var margin = activePrice > 0 ? Math.Round(((activePrice - unitCost) / activePrice) * 100m, 2) : 0m;

        var images = r.Images
            .OrderBy(i => i.SortOrder)
            .Select(i => new RecipeImageDto
            {
                Id = i.Id,
                Url = i.Url,
                PublicId = i.PublicId,
                SortOrder = i.SortOrder
            })
            .ToList();

        if (images.Count == 0 && !string.IsNullOrWhiteSpace(r.ImageUrl))
        {
            images.Add(new RecipeImageDto
            {
                Id = 0,
                Url = r.ImageUrl,
                PublicId = r.ImagePublicId ?? string.Empty,
                SortOrder = 0
            });
        }

        var cover = images.FirstOrDefault();

        return new RecipeDto
        {
            Id = r.Id,
            Name = r.Name,
            Cost = r.Cost,
            FinalWeight = r.FinalWeight,
            Description = r.Description,
            Category = r.Category,
            IsFeatured = r.IsFeatured,
            Margin = margin,
            FixedCostsPercentage = r.FixedCostsPercentage,
            VariableCostsPercentage = r.VariableCostsPercentage,
            ProfitPercentage = r.ProfitPercentage,
            Yield = safeYield,
            CardFeePercentage = r.CardFeePercentage,
            PlatformFeePercentage = r.PlatformFeePercentage,
            SuggestedPrice = suggestedDirect,
            SuggestedPlatformPrice = suggestedPlatform,
            FinalPrice = r.FinalPrice,
            ImageUrl = cover?.Url ?? r.ImageUrl,
            ImagePublicId = !string.IsNullOrWhiteSpace(cover?.PublicId) ? cover.PublicId : r.ImagePublicId,
            ShowInCatalog = r.ShowInCatalog,
            IsSubRecipe = r.IsSubRecipe,
            CurrentIngredientsCost = currentIngredientsCost,
            HasOutdatedIngredientCost = hasOutdatedCost,
            TotalSold = totalSold,
            Ingredients = ingredients,
            SubRecipes = subRecipes,
            ExplodedIngredients = explodedIngredients,
            Images = images
        };
    }
}
