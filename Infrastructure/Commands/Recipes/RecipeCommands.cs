using Domain.Entities;
using Domain.Results;
using MediatR;
using Domain.Contracts.Recipes;

namespace Infrastructure.Commands.Recipes;

public class GetRecipesCommand : IRequest<ResultsData<List<RecipeDto>>>
{
}

public class CreateRecipeCommand : IRequest<ResultsData<int>>
{
    public string Name { get; set; }
    public decimal Cost { get; set; }
}
