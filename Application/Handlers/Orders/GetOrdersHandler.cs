using Domain.Contracts.Orders;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Orders;

namespace Application.Handlers.Orders;

public class GetOrdersHandler
{
    private readonly IOrderRepository _repository;

    public GetOrdersHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<OrderDto>>> Handle(GetOrdersCommand request, CancellationToken cancellationToken)
    {
        StatusOrderEnum? status = null;
        if (!string.IsNullOrWhiteSpace(request.Status) &&
            Enum.TryParse<StatusOrderEnum>(request.Status, true, out var parsed))
        {
            status = parsed;
        }

        var orders = await _repository.GetAllOrders(
            status,
            request.ClientId,
            request.StartDate,
            request.EndDate,
            cancellationToken);

        return new ResultsData<List<OrderDto>>(orders, true);
    }
}
