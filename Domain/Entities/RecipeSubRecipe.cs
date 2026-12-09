namespace Domain.Entities;

public class RecipeSubRecipe
{
    public int Id { get; set; }
    public int ParentRecipeId { get; set; }
    public int SubRecipeId { get; set; }
    public decimal Factor { get; set; } = 1m;
    public int SortOrder { get; set; }

    public Recipe ParentRecipe { get; set; } = null!;
    public Recipe SubRecipe { get; set; } = null!;
}
