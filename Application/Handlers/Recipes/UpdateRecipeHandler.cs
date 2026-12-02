using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Recipes;
using MediatR;

namespace Application.Handlers.Recipes;

public class UpdateRecipeHandler : IRequestHandler<UpdateRecipeCommand, ResultsData<bool>>
{
    private readonly IRecipeRepository _repository;

    public UpdateRecipeHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateRecipeCommand request, CancellationToken cancellationToken)
    {
        var recipe = new Recipe
        {
            Id = request.Id,
            Name = request.Name,
            Cost = request.Cost
        };

        var success = await _repository.UpdateRecipe(recipe, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Recipe not found");
    }
}
