namespace Domain.Contracts.Orders;

public class OrderItemDto
{
    public int RecipeId { get; set; }
    public string RecipeName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Subtotal { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int RecipeId { get; set; }
    public DateTime Date { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? ClientPhone { get; set; }
    public string? ClientLocation { get; set; }
    public string ItemsSummary { get; set; } = string.Empty;
    public string SaleType { get; set; } = "Direct";
    public decimal DeliveryFee { get; set; }
    public decimal PlatformFeeAmount { get; set; }
    public decimal CardFee { get; set; }
    public decimal TotalValue { get; set; }
    public decimal NetProfit { get; set; }
    public decimal CompanyProfit { get; set; }
    public decimal SalaryProfit { get; set; }
    public string Status { get; set; } = "Pending";
    public List<OrderItemDto> Items { get; set; } = new();
}
