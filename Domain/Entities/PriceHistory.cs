namespace Domain.Entities;

public class PriceHistory
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Supplier { get; set; }
    
    public Product Product { get; set; }
}
