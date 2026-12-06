using Domain.Repository;
using Domain.Results;

namespace Application.Handlers.Recipes;

public class UpdateRecipeCatalogVisibilityHandler
{
    private readonly IRecipeRepository _repository;

    public UpdateRecipeCatalogVisibilityHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(int id, bool showInCatalog, CancellationToken cancellationToken)
    {
        var updated = await _repository.UpdateCatalogVisibility(id, showInCatalog, cancellationToken);
        return updated
            ? ResultsData<bool>.Success(true)
            : ResultsData<bool>.Error("Receita não encontrada.");
    }
}
