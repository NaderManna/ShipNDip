using Microsoft.EntityFrameworkCore;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Dashboard;
using ShipNDip.Application.Features.Orders;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(ApplicationDbContext context) : Repository<Order>(context), IOrderRepository
{
    private static readonly OrderStatus[] PurchasedStatuses =
        [OrderStatus.Paid, OrderStatus.Processing, OrderStatus.Shipped, OrderStatus.Delivered];

    public Task<Order?> GetWithItemsAsync(int orderId, CancellationToken ct = default) =>
        Set.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId, ct);

    public async Task<IReadOnlyList<Order>> GetForUserAsync(string userId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<PagedResult<Order>> SearchAsync(OrderSearchQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var orders = Set.AsNoTracking().Include(o => o.Items).AsQueryable();

        if (query.Status.HasValue)
            orders = orders.Where(o => o.Status == query.Status);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            orders = orders.Where(o => o.OrderNumber.Contains(term)
                                       || o.CustomerEmail.Contains(term)
                                       || o.ShippingAddress.FullName.Contains(term));
        }

        var total = await orders.CountAsync(ct);
        var items = await orders
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<Order>(items, total, page, query.PageSize);
    }

    public async Task<IReadOnlyList<Order>> GetRecentAsync(int count, CancellationToken ct = default) =>
        await Set.AsNoTracking().Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(count)
            .ToListAsync(ct);

    public Task<bool> HasPurchasedAsync(string userId, int productId, CancellationToken ct = default) =>
        Set.AnyAsync(o => o.UserId == userId
                          && PurchasedStatuses.Contains(o.Status)
                          && o.Items.Any(i => i.ProductId == productId), ct);

    public Task<decimal> GetRevenueAsync(CancellationToken ct = default) =>
        Set.Where(o => o.PaymentStatus == PaymentStatus.Paid).SumAsync(o => o.Total, ct);

    public Task<int> CountAsync(OrderStatus? status = null, CancellationToken ct = default) =>
        status is null ? Set.CountAsync(ct) : Set.CountAsync(o => o.Status == status, ct);

    public async Task<IReadOnlyList<DailySalesDto>> GetDailySalesAsync(DateTime fromUtc, CancellationToken ct = default)
    {
        var rows = await Set.AsNoTracking()
            .Where(o => o.PaymentStatus == PaymentStatus.Paid && o.PaidAtUtc >= fromUtc)
            .GroupBy(o => o.PaidAtUtc!.Value.Date)
            .Select(g => new { Day = g.Key, Revenue = g.Sum(o => o.Total), Orders = g.Count() })
            .ToListAsync(ct);

        return rows.Select(r => new DailySalesDto(DateOnly.FromDateTime(r.Day), r.Revenue, r.Orders)).ToList();
    }
}
