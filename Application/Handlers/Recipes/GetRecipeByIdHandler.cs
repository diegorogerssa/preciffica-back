using Domain.Contracts.Recipes;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Recipes;

namespace Application.Handlers.Recipes;

public class GetRecipeByIdHandler
{
    private readonly IRecipeRepository _repository;

    public GetRecipeByIdHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<RecipeDto>> Handle(GetRecipeByIdCommand request, CancellationToken cancellationToken)
    {
        var recipe = await _repository.GetRecipeById(request.Id, cancellationToken);
        if (recipe == null)
        {
            return new ResultsData<RecipeDto>(null!, false, "Receita não encontrada.");
        }

        return new ResultsData<RecipeDto>(recipe, true);
    }
}
