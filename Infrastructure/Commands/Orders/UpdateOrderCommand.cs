using Domain.Results;
namespace Infrastructure.Commands.Orders;

public class UpdateOrderCommand
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public DateTime Date { get; set; }
}
