using Domain.Contracts.Orders;
using Domain.Entities;

namespace Domain.Repository;

public interface IOrderRepository
{
    Task<List<OrderDto>> GetAllOrders(CancellationToken cancellationToken);
    Task<int> CreateOrder(Order order, CancellationToken cancellationToken);
    Task<bool> UpdateOrder(Order order, CancellationToken cancellationToken);
    Task<bool> DeleteOrder(int id, CancellationToken cancellationToken);
    
    // Dashboard methods
    Task<DashboardMetrics> GetDashboardMetrics(CancellationToken cancellationToken);
    Task<List<FinancialPerformance>> GetFinancialPerformance(CancellationToken cancellationToken);
    Task<List<TopSellingProduct>> GetTopSellingProducts(CancellationToken cancellationToken);
}
