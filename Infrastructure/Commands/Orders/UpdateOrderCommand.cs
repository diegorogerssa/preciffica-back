namespace Infrastructure.Commands.Orders;

public class UpdateOrderCommand
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public List<OrderItemInput>? Items { get; set; }
    public string? SaleType { get; set; }
    public decimal DeliveryFee { get; set; }
    public DateTime Date { get; set; }
    public string? Status { get; set; }
}
