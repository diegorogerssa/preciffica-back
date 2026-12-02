namespace Domain.Entities;

public class FinancialPerformance
{
    public string Day { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
}

public class TopSellingProduct
{
    public string Name { get; set; }
    public int Quantity { get; set; }
}
