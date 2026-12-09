using Domain.Entities;
using Domain.Results;
namespace Domain.Contracts.Recipes;

public class UpdateRecipeCatalogVisibilityRequest
{
    public bool ShowInCatalog { get; set; }
}

public class RecipeImageDto
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string PublicId { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public class RecipeIngredientDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "g";
    public decimal Cost { get; set; }
}

public class RecipeSubRecipeDto
{
    public int SubRecipeId { get; set; }
    public string SubRecipeName { get; set; } = string.Empty;
    public decimal Factor { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Cost { get; set; }
    public decimal FinalWeight { get; set; }
}

public class ExplodedIngredientDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal TotalQuantity { get; set; }
    public string Unit { get; set; } = "g";
    public decimal TotalCost { get; set; }
}

public class RecipeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public decimal FinalWeight { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public bool IsFeatured { get; set; }
    public decimal Margin { get; set; }
    public decimal FixedCostsPercentage { get; set; }
    public decimal VariableCostsPercentage { get; set; }
    public decimal ProfitPercentage { get; set; }
    public decimal Yield { get; set; }
    public decimal CardFeePercentage { get; set; }
    public decimal PlatformFeePercentage { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal SuggestedPlatformPrice { get; set; }
    public decimal FinalPrice { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImagePublicId { get; set; }
    public bool ShowInCatalog { get; set; } = true;
    public bool IsSubRecipe { get; set; }
    public decimal CurrentIngredientsCost { get; set; }
    public bool HasOutdatedIngredientCost { get; set; }
    public int TotalSold { get; set; }
    public List<RecipeIngredientDto> Ingredients { get; set; } = new();
    public List<RecipeSubRecipeDto> SubRecipes { get; set; } = new();
    public List<ExplodedIngredientDto> ExplodedIngredients { get; set; } = new();
    public List<RecipeImageDto> Images { get; set; } = new();
}
