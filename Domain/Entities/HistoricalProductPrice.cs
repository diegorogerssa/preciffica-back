namespace Domain.Entities;

public class HistoricalProductPrice
{
    public int Id { get; set; }
    public decimal price { get; set; }
    public DateTime dateRecorded { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; }
}