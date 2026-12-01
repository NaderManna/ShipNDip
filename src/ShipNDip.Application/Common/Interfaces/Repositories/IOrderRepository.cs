using ShipNDip.Application.Features.Dashboard;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetWithItemsAsync(int orderId, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task<PagedResult<Order>> SearchAsync(OrderSearchQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<Order>> GetRecentAsync(int count, CancellationToken ct = default);

    /// <summary>True when the user has a paid (or later) order that contains the product.</summary>
    Task<bool> HasPurchasedAsync(string userId, int productId, CancellationToken ct = default);

    Task<decimal> GetRevenueAsync(CancellationToken ct = default);
    Task<int> CountAsync(OrderStatus? status = null, CancellationToken ct = default);
    Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(DateTime fromUtc, CancellationToken ct = default);
}
