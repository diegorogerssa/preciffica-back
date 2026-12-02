using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Recipes;
using MediatR;

namespace Application.Handlers.Recipes;

public class DeleteRecipeHandler : IRequestHandler<DeleteRecipeCommand, ResultsData<bool>>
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
