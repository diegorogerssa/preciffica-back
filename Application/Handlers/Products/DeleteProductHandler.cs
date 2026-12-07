using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Products;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Products;

public class DeleteProductHandler
{
    private readonly IProductRepository _repository;

    public DeleteProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var linkedRecipesCount = await _repository.CountLinkedRecipes(request.Id, cancellationToken);
        if (linkedRecipesCount > 0)
        {
            var receitaLabel = linkedRecipesCount == 1 ? "1 receita" : $"{linkedRecipesCount} receitas";
            return new ResultsData<bool>(
                false,
                false,
                $"Não é possível excluir este ingrediente pois ele está vinculado a {receitaLabel}.");
        }

        try
        {
            var success = await _repository.DeleteProduct(request.Id, cancellationToken);
            return success
                ? new ResultsData<bool>(true, true)
                : new ResultsData<bool>(false, false, "Ingrediente não encontrado.");
        }
        catch (DbUpdateException)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não é possível excluir este ingrediente pois existem receitas ou históricos vinculados a ele.");
        }
    }
}
