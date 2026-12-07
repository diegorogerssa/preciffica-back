using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Orders;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Orders;

public class DeleteOrderHandler
{
    private readonly IOrderRepository _repository;

    public DeleteOrderHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteOrderCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var success = await _repository.DeleteOrder(request.Id, cancellationToken);
            return success
                ? new ResultsData<bool>(true, true)
                : new ResultsData<bool>(false, false, "Pedido não encontrado.");
        }
        catch (DbUpdateException)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não foi possível excluir este pedido pois existem registros financeiros vinculados.");
        }
    }
}
