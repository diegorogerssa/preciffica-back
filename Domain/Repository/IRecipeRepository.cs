using Domain.Contracts.Recipes;
using Domain.Entities;

namespace Domain.Repository;

public interface IRecipeRepository
{
    Task<List<RecipeDto>> GetAllRecipes(CancellationToken cancellationToken);
    Task<RecipeDto?> GetRecipeById(int id, CancellationToken cancellationToken);
    Task<int> CreateRecipe(Recipe recipe, CancellationToken cancellationToken);
    Task<bool> UpdateRecipe(Recipe recipe, CancellationToken cancellationToken);
    Task<bool> UpdateCatalogVisibility(int id, bool showInCatalog, CancellationToken cancellationToken);
    Task<int> CountLinkedOrders(int id, CancellationToken cancellationToken);
    Task<List<string>> GetParentRecipeNamesUsingSubRecipe(int subRecipeId, CancellationToken cancellationToken);
    Task<(bool IsValid, string? Error)> ValidateSubRecipes(
        int? parentRecipeId,
        IReadOnlyList<(int SubRecipeId, decimal Factor)> subRecipes,
        CancellationToken cancellationToken);
    Task<bool> DeleteRecipe(int id, CancellationToken cancellationToken);
    Task<List<RecipePriceHistory>?> GetRecipePriceHistory(int recipeId, CancellationToken cancellationToken);
}
