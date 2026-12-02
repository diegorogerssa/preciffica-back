namespace Domain.Entities;

public class DashboardMetrics
{
    public decimal TotalRevenue { get; set; }
    public decimal NetProfit { get; set; }
    public int OrdersCount { get; set; }
    public int StockAlertsCount { get; set; }
    public decimal MarginPercentage { get; set; }
}
