using Domain.Results;
namespace Infrastructure.Commands.Products;

public class AddPriceHistoryCommand
{
    public int ProductId { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Supplier { get; set; }
}

public class GetPriceHistoryQuery
{
    public int ProductId { get; set; }
}

public class PriceHistoryDto
{
    public int Id { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Supplier { get; set; }
}
