using Domain.Entities;
using Domain.Results;
using Domain.Contracts.Recipes;

namespace Infrastructure.Commands.Recipes;

public class GetRecipesCommand
{
}

public class GetRecipeByIdCommand
{
    public int Id { get; set; }
}

public class RecipeIngredientInput
{
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }
}

public class RecipeSubRecipeInput
{
    public int SubRecipeId { get; set; }
    public decimal Factor { get; set; } = 1m;
}

public class RecipeImageInput
{
    public string Url { get; set; } = string.Empty;
    public string? PublicId { get; set; }
    public int SortOrder { get; set; }
}

public class CreateRecipeCommand
{
    public string Name { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public decimal FinalWeight { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public bool IsFeatured { get; set; }
    public decimal FixedCostsPercentage { get; set; }
    public decimal VariableCostsPercentage { get; set; }
    public decimal ProfitPercentage { get; set; } = 100m;
    public decimal Yield { get; set; } = 1m;
    public decimal CardFeePercentage { get; set; }
    public decimal PlatformFeePercentage { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal SuggestedPlatformPrice { get; set; }
    public decimal FinalPrice { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImagePublicId { get; set; }
    public bool ShowInCatalog { get; set; } = true;
    public bool IsSubRecipe { get; set; }
    public List<RecipeIngredientInput>? Ingredients { get; set; }
    public List<RecipeSubRecipeInput>? SubRecipes { get; set; }
    public List<RecipeImageInput>? Images { get; set; }
}
