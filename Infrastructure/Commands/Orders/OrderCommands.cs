namespace Infrastructure.Commands.Orders;

public class GetOrdersCommand
{
    public string? Status { get; set; }
    public int? ClientId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class OrderItemInput
{
    public int RecipeId { get; set; }
    public int Quantity { get; set; } = 1;
}

public class CreateOrderCommand
{
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public List<OrderItemInput>? Items { get; set; }
    public string? SaleType { get; set; } // "direct" | "ifood" | "platform"
    public decimal DeliveryFee { get; set; }
    public DateTime Date { get; set; }
    public string? Status { get; set; }
}

public class UpdateOrderStatusCommand
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
}
