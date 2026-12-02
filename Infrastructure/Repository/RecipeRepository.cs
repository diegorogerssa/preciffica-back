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
            .Select(r => new RecipeDto
            {
                Id = r.Id,
                Name = r.Name,
                Cost = r.Cost,
                Margin = 0,
                SuggestedPrice = 0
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
