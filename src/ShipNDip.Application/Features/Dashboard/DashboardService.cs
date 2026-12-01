using ShipNDip.Application.Common.Interfaces;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Application.Features.Users;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Features.Dashboard;

public sealed record DailySalesDto(DateOnly Date, decimal Revenue, int Orders);

public sealed record LowStockDto(int Id, string Name, int StockQuantity);

public sealed record DashboardDto(
    decimal TotalRevenue,
    int TotalOrders,
    int OrdersAwaitingAction,
    int ProductCount,
    int CustomerCount,
    IReadOnlyList<DailySalesDto> Last7Days,
    IReadOnlyList<OrderSummaryDto> RecentOrders,
    IReadOnlyList<LowStockDto> LowStock);

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken ct = default);
}

public sealed class DashboardService(
    IOrderRepository orders,
    IProductRepository products,
    IUserService users,
    IDateTimeProvider clock) : IDashboardService
{
    private const int LowStockThreshold = 5;
    private const int Days = 7;

    public async Task<DashboardDto> GetAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.UtcNow);
        var from = today.AddDays(-(Days - 1));

        // DbContext is not thread-safe, so queries run one after another.
        var revenue = await orders.GetRevenueAsync(ct);
        var totalOrders = await orders.CountAsync(null, ct);
        var awaiting = await orders.CountAsync(OrderStatus.Paid, ct) + await orders.CountAsync(OrderStatus.Processing, ct);
        var productCount = await products.CountAsync(ct);
        var customerCount = await users.CountCustomersAsync(ct);
        var sales = await orders.GetDailySalesAsync(from.ToDateTime(TimeOnly.MinValue), ct);
        var recent = await orders.GetRecentAsync(6, ct);
        var lowStock = await products.GetLowStockAsync(LowStockThreshold, 6, ct);

        // Fill in days with no sales so the chart always shows 7 bars.
        var last7 = Enumerable.Range(0, Days)
            .Select(i => from.AddDays(i))
            .Select(d => sales.FirstOrDefault(s => s.Date == d) ?? new DailySalesDto(d, 0, 0))
            .ToList();

        return new DashboardDto(
            revenue,
            totalOrders,
            awaiting,
            productCount,
            customerCount,
            last7,
            recent.Select(o => o.ToSummary()).ToList(),
            lowStock.Select(p => new LowStockDto(p.Id, p.Name, p.StockQuantity)).ToList());
    }
}
