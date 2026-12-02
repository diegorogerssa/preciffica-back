using Domain.Entities;
using Domain.Results;
using MediatR;
using Domain.Contracts.Orders;

namespace Infrastructure.Commands.Orders;

public class GetOrdersCommand : IRequest<ResultsData<List<OrderDto>>>
{
}

public class CreateOrderCommand : IRequest<ResultsData<int>>
{
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public DateTime Date { get; set; }
}
