using Domain.Contracts.Orders;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Orders;

namespace Application.Handlers.Orders;

public class GetOrderByIdHandler
{
    private readonly IOrderRepository _repository;

    public GetOrderByIdHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<OrderDto>> Handle(int id, CancellationToken cancellationToken)
    {
        var order = await _repository.GetOrderById(id, cancellationToken);
        if (order == null)
        {
            return new ResultsData<OrderDto>(null!, false, "Pedido não encontrado.");
        }

        return new ResultsData<OrderDto>(order, true);
    }
}

public class UpdateOrderStatusHandler
{
    private readonly IOrderRepository _repository;

    public UpdateOrderStatusHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<StatusOrderEnum>(request.Status, true, out var parsedStatus))
        {
            return new ResultsData<bool>(false, false, "Status inválido. Utilize Pending, Processing, Completed ou Cancelled.");
        }

        var success = await _repository.UpdateOrderStatus(request.Id, parsedStatus, cancellationToken);
        return success
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Pedido não encontrado.");
    }
}
