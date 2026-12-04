using Domain.Contracts.Recipes;
using Domain.Entities;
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
        var totalProfitPct = await GetTotalProfitPercentage(ownerId, cancellationToken);

        var recipes = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .ToListAsync(cancellationToken);

        return recipes.Select(r => MapToDto(r, totalProfitPct)).ToList();
    }

    public async Task<RecipeDto?> GetRecipeById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var totalProfitPct = await GetTotalProfitPercentage(ownerId, cancellationToken);

        var recipe = await _context.Recipes
            .Where(r => r.OwnerId == ownerId)
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        return recipe == null ? null : MapToDto(recipe, totalProfitPct);
    }

    public async Task<int> CreateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        recipe.OwnerId = ownerId;

        // Validar que todos os ingredientes informados pertencem ao usuário autenticado
        if (recipe.RecipeProducts.Count > 0)
        {
            var requestedIds = recipe.RecipeProducts.Select(rp => rp.ProductId).Distinct().ToList();
            var ownedIds = await _context.Products
                .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            var ownedSet = ownedIds.ToHashSet();
            recipe.RecipeProducts = recipe.RecipeProducts
                .Where(rp => ownedSet.Contains(rp.ProductId))
                .ToList();
        }

        var totalProfitPct = await GetTotalProfitPercentage(ownerId, cancellationToken);
        RecalculateSuggestedPrices(recipe, totalProfitPct);

        _context.Recipes.Add(recipe);
        await _context.SaveChangesAsync(cancellationToken);
        return recipe.Id;
    }

    public async Task<bool> UpdateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Recipes
            .Include(r => r.RecipeProducts)
            .FirstOrDefaultAsync(r => r.Id == recipe.Id && r.OwnerId == ownerId, cancellationToken);

        if (existing == null) return false;

        var oldImagePublicId = existing.ImagePublicId;
        var imageChangedOrRemoved =
            !string.IsNullOrWhiteSpace(oldImagePublicId) &&
            !string.Equals(oldImagePublicId, recipe.ImagePublicId, StringComparison.Ordinal);

        existing.Name = recipe.Name;
        existing.Cost = recipe.Cost;
        existing.FinalWeight = recipe.FinalWeight;
        existing.Description = recipe.Description;
        existing.ImageUrl = recipe.ImageUrl;
        existing.ImagePublicId = recipe.ImagePublicId;
        existing.FixedCostsPercentage = recipe.FixedCostsPercentage;
        existing.VariableCostsPercentage = recipe.VariableCostsPercentage;
        existing.CardFeePercentage = recipe.CardFeePercentage;
        existing.PlatformFeePercentage = recipe.PlatformFeePercentage;
        existing.FinalPrice = recipe.FinalPrice;

        var totalProfitPct = await GetTotalProfitPercentage(ownerId, cancellationToken);
        RecalculateSuggestedPrices(existing, totalProfitPct);

        var requestedIds = recipe.RecipeProducts.Select(rp => rp.ProductId).Distinct().ToList();
        var ownedSet = requestedIds.Count > 0
            ? (await _context.Products
                .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken)).ToHashSet()
            : new HashSet<int>();

        _context.RecipeProducts.RemoveRange(existing.RecipeProducts);
        existing.RecipeProducts = recipe.RecipeProducts
            .Where(rp => ownedSet.Contains(rp.ProductId))
            .Select(rp => new RecipeProduct
            {
                RecipeId = existing.Id,
                ProductId = rp.ProductId,
                Quantity = rp.Quantity
            }).ToList();

        await _context.SaveChangesAsync(cancellationToken);

        if (imageChangedOrRemoved && !string.IsNullOrWhiteSpace(oldImagePublicId))
        {
            await _imageStorage.DeleteImageAsync(oldImagePublicId, cancellationToken);
        }

        return true;
    }

    public async Task<bool> DeleteRecipe(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var recipe = await _context.Recipes
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == ownerId, cancellationToken);
        if (recipe == null) return false;

        var publicIdToDelete = recipe.ImagePublicId;

        _context.Recipes.Remove(recipe);
        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(publicIdToDelete))
        {
            await _imageStorage.DeleteImageAsync(publicIdToDelete, cancellationToken);
        }

        return true;
    }

    private async Task<decimal> GetTotalProfitPercentage(int ownerId, CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);
        return settings != null
            ? settings.CompanyProfitPercentage + settings.SalaryProfitPercentage
            : 30m;
    }

    private static void RecalculateSuggestedPrices(Recipe recipe, decimal totalProfitPct)
    {
        var costWithTaxes = recipe.Cost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
        var directDenominator = 1m - (totalProfitPct + recipe.CardFeePercentage) / 100m;
        var platformDenominator = 1m - (totalProfitPct + recipe.CardFeePercentage + recipe.PlatformFeePercentage) / 100m;

        recipe.SuggestedPrice = directDenominator > 0 ? Math.Round(costWithTaxes / directDenominator, 2) : 0m;
        recipe.SuggestedPlatformPrice = platformDenominator > 0 ? Math.Round(costWithTaxes / platformDenominator, 2) : 0m;
    }

    private static RecipeDto MapToDto(Recipe r, decimal totalProfitPct)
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

        var costWithTaxes = r.Cost * (1m + (r.FixedCostsPercentage + r.VariableCostsPercentage) / 100m);
        var directDenom = 1m - (totalProfitPct + r.CardFeePercentage) / 100m;
        var platformDenom = 1m - (totalProfitPct + r.CardFeePercentage + r.PlatformFeePercentage) / 100m;

        var suggestedDirect = r.SuggestedPrice > 0
            ? r.SuggestedPrice
            : (directDenom > 0 ? Math.Round(costWithTaxes / directDenom, 2) : 0m);

        var suggestedPlatform = r.SuggestedPlatformPrice > 0
            ? r.SuggestedPlatformPrice
            : (platformDenom > 0 ? Math.Round(costWithTaxes / platformDenom, 2) : 0m);

        var activePrice = r.FinalPrice > 0 ? r.FinalPrice : suggestedDirect;
        var margin = activePrice > 0 ? Math.Round(((activePrice - r.Cost) / activePrice) * 100m, 2) : 0m;

        return new RecipeDto
        {
            Id = r.Id,
            Name = r.Name,
            Cost = r.Cost,
            FinalWeight = r.FinalWeight,
            Description = r.Description,
            Margin = margin,
            FixedCostsPercentage = r.FixedCostsPercentage,
            VariableCostsPercentage = r.VariableCostsPercentage,
            CardFeePercentage = r.CardFeePercentage,
            PlatformFeePercentage = r.PlatformFeePercentage,
            SuggestedPrice = suggestedDirect,
            SuggestedPlatformPrice = suggestedPlatform,
            FinalPrice = r.FinalPrice,
            ImageUrl = r.ImageUrl,
            ImagePublicId = r.ImagePublicId,
            CurrentIngredientsCost = currentIngredientsCost,
            HasOutdatedIngredientCost = hasOutdatedCost,
            Ingredients = ingredients
        };
    }
}
