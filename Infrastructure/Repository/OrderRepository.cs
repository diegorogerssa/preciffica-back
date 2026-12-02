using Domain.Contracts.Orders;
using Domain.Entities;
using Domain.Repository;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class OrderRepository : IOrderRepository
{
    private readonly DataContext _context;

    public OrderRepository(DataContext context)
    {
        _context = context;
    }

    public async Task<List<OrderDto>> GetAllOrders(CancellationToken cancellationToken)
    {
        return await _context.Orders
            .Include(o => o.User)
            .Include(o => o.Recipe)
            .Include(o => o.Price)
            .OrderByDescending(o => o.DateOrder)
            .Select(o => new OrderDto
            {
                Id = o.Id,
                Date = o.DateOrder,
                ClientName = o.User.Name,
                ItemsSummary = $"1 items - {o.Recipe.Name}",
                TotalValue = o.Price != null ? o.Price.CompanyProfit + o.Price.ProfitSalary + o.Price.TaxExpenses + o.Price.ValueCardFee + o.Price.ValuePlatformFeeId : 0,
                NetProfit = o.Price != null ? o.Price.CompanyProfit : 0,
                Status = o.Status.ToString()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CreateOrder(Order order, CancellationToken cancellationToken)
    {
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);
        return order.Id;
    }

    public async Task<bool> UpdateOrder(Order order, CancellationToken cancellationToken)
    {
        var existing = await _context.Orders.FindAsync(new object[] { order.Id }, cancellationToken);
        if (existing == null) return false;

        existing.UserId = order.UserId;
        existing.RecipeId = order.RecipeId;
        existing.DateOrder = order.DateOrder;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync(new object[] { id }, cancellationToken);
        if (order == null) return false;

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<DashboardMetrics> GetDashboardMetrics(CancellationToken cancellationToken)
    {
        var totalRevenue = await _context.Orders
            .Include(o => o.Price)
            .SumAsync(o => o.Price != null ? o.Price.CompanyProfit + o.Price.ProfitSalary + o.Price.TaxExpenses + o.Price.ValueCardFee + o.Price.ValuePlatformFeeId : 0, cancellationToken);

        var netProfit = await _context.Orders
            .Include(o => o.Price)
            .SumAsync(o => o.Price != null ? o.Price.CompanyProfit : 0, cancellationToken);

        var ordersCount = await _context.Orders.CountAsync(cancellationToken);

        var stockAlertsCount = await _context.Products
            .CountAsync(p => p.PackageQuantity < 5, cancellationToken);

        return new DashboardMetrics
        {
            TotalRevenue = totalRevenue,
            NetProfit = netProfit,
            OrdersCount = ordersCount,
            StockAlertsCount = stockAlertsCount,
            MarginPercentage = totalRevenue > 0 ? (netProfit / totalRevenue) * 100 : 0
        };
    }

    public async Task<List<FinancialPerformance>> GetFinancialPerformance(CancellationToken cancellationToken)
    {
        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        
        return await _context.Orders
            .Include(o => o.Price)
            .Where(o => o.DateOrder >= sevenDaysAgo)
            .GroupBy(o => o.DateOrder.Date)
            .Select(g => new FinancialPerformance
            {
                Day = g.Key.ToString("ddd"),
                Revenue = g.Sum(o => o.Price != null ? o.Price.CompanyProfit + o.Price.ProfitSalary + o.Price.TaxExpenses + o.Price.ValueCardFee + o.Price.ValuePlatformFeeId : 0),
                Cost = g.Sum(o => o.Price != null ? o.Price.TaxExpenses + o.Price.ValueCardFee + o.Price.ValuePlatformFeeId : 0)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TopSellingProduct>> GetTopSellingProducts(CancellationToken cancellationToken)
    {
        return await _context.Orders
            .Include(o => o.Recipe)
            .GroupBy(o => o.Recipe.Name)
            .Select(g => new TopSellingProduct
            {
                Name = g.Key,
                Quantity = g.Count()
            })
            .OrderByDescending(x => x.Quantity)
            .Take(5)
            .ToListAsync(cancellationToken);
    }
}
