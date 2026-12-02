using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Recipes;
using MediatR;

namespace Application.Handlers.Recipes;

public class CreateRecipeHandler : IRequestHandler<CreateRecipeCommand, ResultsData<int>>
{
    private readonly IRecipeRepository _repository;

    public CreateRecipeHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateRecipeCommand request, CancellationToken cancellationToken)
    {
        var recipe = new Recipe
        {
            Name = request.Name,
            Cost = request.Cost
        };

        var recipeId = await _repository.CreateRecipe(recipe, cancellationToken);
        return new ResultsData<int>(recipeId);
    }
}
