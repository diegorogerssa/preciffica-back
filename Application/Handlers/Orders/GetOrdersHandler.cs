using Domain.Contracts.Orders;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Orders;
using MediatR;

namespace Application.Handlers.Orders;

public class GetOrdersHandler : IRequestHandler<GetOrdersCommand, ResultsData<List<OrderDto>>>
{
    private readonly IOrderRepository _repository;

    public GetOrdersHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<OrderDto>>> Handle(GetOrdersCommand request, CancellationToken cancellationToken)
    {
        var orders = await _repository.GetAllOrders(cancellationToken);
        return new ResultsData<List<OrderDto>>(orders);
    }
}
