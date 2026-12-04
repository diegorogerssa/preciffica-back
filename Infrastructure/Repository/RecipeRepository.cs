using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Repository;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class RecipeRepository : IRecipeRepository
{
    private readonly DataContext _context;

    public RecipeRepository(DataContext context)
    {
        _context = context;
    }

    public async Task<List<RecipeDto>> GetAllRecipes(CancellationToken cancellationToken)
    {
        return await _context.Recipes
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Select(r => new RecipeDto
            {
                Id = r.Id,
                Name = r.Name,
                Cost = r.Cost,
                Margin = 0,
                SuggestedPrice = r.SuggestedPrice,
                FinalPrice = r.FinalPrice,
                ImageUrl = r.ImageUrl,
                Ingredients = r.RecipeProducts.Select(rp => new RecipeIngredientDto
                {
                    ProductId = rp.ProductId,
                    ProductName = rp.Product != null ? rp.Product.Name : string.Empty,
                    Quantity = rp.Quantity,
                    Unit = rp.Product != null ? rp.Product.Unit.ToString() : "g",
                    Cost = rp.Product != null && rp.Product.PackageQuantity > 0
                        ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                        : 0
                }).ToList()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CreateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        _context.Recipes.Add(recipe);
        await _context.SaveChangesAsync(cancellationToken);
        return recipe.Id;
    }

    public async Task<bool> UpdateRecipe(Recipe recipe, CancellationToken cancellationToken)
    {
        var existing = await _context.Recipes.FindAsync(new object[] { recipe.Id }, cancellationToken);
        if (existing == null) return false;

        existing.Name = recipe.Name;
        existing.Cost = recipe.Cost;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteRecipe(int id, CancellationToken cancellationToken)
    {
        var recipe = await _context.Recipes.FindAsync(new object[] { id }, cancellationToken);
        if (recipe == null) return false;

        _context.Recipes.Remove(recipe);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
