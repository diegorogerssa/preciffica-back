using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Recipes;
namespace Application.Handlers.Recipes;

public class DeleteRecipeHandler
{
    private readonly IRecipeRepository _repository;

    public DeleteRecipeHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteRecipeCommand request, CancellationToken cancellationToken)
    {
        var success = await _repository.DeleteRecipe(request.Id, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Recipe not found");
    }
}
