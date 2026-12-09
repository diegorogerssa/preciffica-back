using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Recipes;
using Microsoft.EntityFrameworkCore;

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
        var linkedOrdersCount = await _repository.CountLinkedOrders(request.Id, cancellationToken);
        if (linkedOrdersCount > 0)
        {
            var pedidoLabel = linkedOrdersCount == 1 ? "1 pedido registrado" : $"{linkedOrdersCount} pedidos registrados";
            return new ResultsData<bool>(
                false,
                false,
                $"Não é possível excluir esta receita pois ela está vinculada a {pedidoLabel}. Para removê-la das vendas sem perder o histórico, oculte-a da vitrine.");
        }

        var parentRecipeNames = await _repository.GetParentRecipeNamesUsingSubRecipe(request.Id, cancellationToken);
        if (parentRecipeNames.Count > 0)
        {
            return new ResultsData<bool>(
                false,
                false,
                $"Não é possível excluir esta sub-receita pois ela está vinculada às receitas: {string.Join(", ", parentRecipeNames)}.");
        }

        try
        {
            var success = await _repository.DeleteRecipe(request.Id, cancellationToken);
            return success
                ? new ResultsData<bool>(true, true)
                : new ResultsData<bool>(false, false, "Receita não encontrada.");
        }
        catch (DbUpdateException)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não foi possível excluir esta receita pois existem registros vinculados a ela.");
        }
    }
}
