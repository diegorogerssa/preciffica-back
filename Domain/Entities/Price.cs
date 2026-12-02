namespace Domain.Entities;

public class Price
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public decimal CompanyProfit { get; set; }
    public decimal ProfitSalary { get; set; }
    public decimal TaxExpenses { get; set; }
    public decimal ValueCardFee { get; set; }
    public decimal ValuePlatformFeeId { get; set; }
    
    public Order Order { get; set; }
}