using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Recipes;
using MediatR;

namespace Application.Handlers.Recipes;

public class GetRecipesHandler : IRequestHandler<GetRecipesCommand, ResultsData<List<RecipeDto>>>
{
    private readonly IRecipeRepository _repository;

    public GetRecipesHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<RecipeDto>>> Handle(GetRecipesCommand request, CancellationToken cancellationToken)
    {
        var recipes = await _repository.GetAllRecipes(cancellationToken);
        return new ResultsData<List<RecipeDto>>(recipes);
    }
}
