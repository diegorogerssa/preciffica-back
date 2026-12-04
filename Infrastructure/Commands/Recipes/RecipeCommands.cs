using Domain.Entities;
using Domain.Results;
using Domain.Contracts.Recipes;

namespace Infrastructure.Commands.Recipes;

public class GetRecipesCommand
{
}

public class RecipeIngredientInput
{
    public int ProductId { get; set; }
    public decimal Quantity { get; set; }
}

public class CreateRecipeCommand
{
    public string Name { get; set; }
    public decimal Cost { get; set; }
    public decimal FinalPrice { get; set; }
    public string? ImageUrl { get; set; }
    public List<RecipeIngredientInput>? Ingredients { get; set; }
}
