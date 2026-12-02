using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Orders;

public class UpdateOrderCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public DateTime Date { get; set; }
}
