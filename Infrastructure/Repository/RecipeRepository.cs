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
            .ToListAsync(cancellationToken);

        var salesByRecipe = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.OwnerId == ownerId && oi.Order.Status != StatusOrderEnum.Cancelled)
            .GroupBy(oi => oi.RecipeId)
            .Select(g => new { RecipeId = g.Key, TotalSold = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.RecipeId, x => x.TotalSold, cancellationToken);

        return recipes.Select(r => MapToDto(r, salesByRecipe.GetValueOrDefault(r.Id, 0))).ToList();
    }

    public async Task<RecipeDto?> GetRecipeById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;

        var recipe = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.Images)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (recipe == null) return null;

        var totalSold = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.RecipeId == id
                         && oi.Order.OwnerId == ownerId
                         && oi.Order.Status != StatusOrderEnum.Cancelled)
            .SumAsync(oi => (int?)oi.Quantity, cancellationToken) ?? 0;

        return MapToDto(recipe, totalSold);
    }

    public async Task<int> CreateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        recipe.OwnerId = ownerId;
        recipe.Yield = recipe.Yield > 0 ? recipe.Yield : 1m;
        if (recipe.ProfitPercentage < 0) recipe.ProfitPercentage = 0m;

        // Validar que todos os ingredientes informados pertencem ao usuário autenticado
        if (recipe.RecipeProducts.Count > 0)
        {
            var requestedIds = recipe.RecipeProducts.Select(rp => rp.ProductId).Distinct().ToList();
            var ownedProducts = await _context.Products
                .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            recipe.RecipeProducts = recipe.RecipeProducts
                .Where(rp => ownedProducts.ContainsKey(rp.ProductId))
                .ToList();

            recipe.FinalWeight = CalculateApproximateWeightGrams(recipe.RecipeProducts, ownedProducts);
        }
        else
        {
            recipe.FinalWeight = 0m;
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

        existing.FinalWeight = CalculateApproximateWeightGrams(existing.RecipeProducts, ownedProducts);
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

    private static RecipeDto MapToDto(Recipe r, int totalSold)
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

        var currentIngredientsCost = Math.Round(
            r.RecipeProducts.Sum(rp =>
                rp.Product != null && rp.Product.PackageQuantity > 0
                    ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                    : 0m),
            2);
        var hasOutdatedCost = ingredients.Count > 0 && Math.Abs(currentIngredientsCost - r.Cost) >= 0.01m;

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
            CurrentIngredientsCost = currentIngredientsCost,
            HasOutdatedIngredientCost = hasOutdatedCost,
            TotalSold = totalSold,
            Ingredients = ingredients,
            Images = images
        };
    }
}
