using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Clients;

public class DeleteClientHandler
{
    private readonly IClientRepository _repository;

    public DeleteClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteClientCommand request, CancellationToken cancellationToken)
    {
        var ordersCount = await _repository.CountLinkedOrders(request.Id, cancellationToken);
        if (ordersCount > 0)
        {
            var pedidoLabel = ordersCount == 1 ? "1 pedido vinculado" : $"{ordersCount} pedidos vinculados";
            return new ResultsData<bool>(
                false,
                false,
                $"Não é possível excluir este cliente pois ele possui {pedidoLabel}.");
        }

        try
        {
            var success = await _repository.DeleteClient(request.Id, cancellationToken);
            return success
                ? new ResultsData<bool>(true, true)
                : new ResultsData<bool>(false, false, "Cliente não encontrado.");
        }
        catch (DbUpdateException)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não foi possível excluir este cliente pois ele possui registros vinculados.");
        }
    }
}
