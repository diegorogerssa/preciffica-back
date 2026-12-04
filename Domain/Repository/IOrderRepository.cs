using Domain.Contracts.Orders;
using Domain.Entities;
using Domain.Entities.Enums;

namespace Domain.Repository;

public interface IOrderRepository
{
    Task<List<OrderDto>> GetAllOrders(
        StatusOrderEnum? status = null,
        int? clientId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);
    Task<OrderDto?> GetOrderById(int id, CancellationToken cancellationToken);
    Task<int> CreateOrder(Order order, CancellationToken cancellationToken);
    Task<bool> UpdateOrder(Order order, CancellationToken cancellationToken);
    Task<bool> UpdateOrderStatus(int id, StatusOrderEnum status, CancellationToken cancellationToken);
    Task<bool> DeleteOrder(int id, CancellationToken cancellationToken);

    // Dashboard methods
    Task<DashboardMetrics> GetDashboardMetrics(int? days, CancellationToken cancellationToken);
    Task<List<FinancialPerformance>> GetFinancialPerformance(int days, CancellationToken cancellationToken);
    Task<List<TopSellingProduct>> GetTopSellingProducts(int? days, CancellationToken cancellationToken);
}
