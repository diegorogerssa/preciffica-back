using Domain.Entities;
using Domain.Results;
using Domain.Contracts.Recipes;

namespace Infrastructure.Commands.Recipes;

public class GetRecipesCommand
{
}

public class CreateRecipeCommand
{
    public string Name { get; set; }
    public decimal Cost { get; set; }
}
