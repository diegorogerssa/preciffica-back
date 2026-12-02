using Domain.Entities;
using Domain.Results;
using Domain.Contracts.Orders;

namespace Infrastructure.Commands.Orders;

public class GetOrdersCommand
{
}

public class CreateOrderCommand
{
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public DateTime Date { get; set; }
}
