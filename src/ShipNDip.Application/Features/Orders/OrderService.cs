using Microsoft.Extensions.Logging;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Features.Orders;

public interface IOrderService
{
    // Customer
    Task<IReadOnlyList<OrderSummaryDto>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task<OrderDetailsDto?> GetDetailsForUserAsync(string userId, int orderId, CancellationToken ct = default);
    Task<Result> CancelForUserAsync(string userId, int orderId, CancellationToken ct = default);

    // Admin
    Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderSearchQuery query, CancellationToken ct = default);
    Task<OrderDetailsDto?> GetDetailsAsync(int orderId, CancellationToken ct = default);
    Task<Result> UpdateStatusAsync(int orderId, OrderStatus newStatus, CancellationToken ct = default);
}

public sealed class OrderService(
    IOrderRepository orders,
    IProductRepository products,
    ILogger<OrderService> logger) : IOrderService
{
    public async Task<IReadOnlyList<OrderSummaryDto>> GetForUserAsync(string userId, CancellationToken ct = default)
    {
        var list = await orders.GetForUserAsync(userId, ct);
        return list.Select(o => o.ToSummary()).ToList();
    }

    public async Task<OrderDetailsDto?> GetDetailsForUserAsync(string userId, int orderId, CancellationToken ct = default)
    {
        var order = await orders.GetWithItemsAsync(orderId, ct);
        return order is null || order.UserId != userId ? null : order.ToDetails();
    }

    public async Task<Result> CancelForUserAsync(string userId, int orderId, CancellationToken ct = default)
    {
        var order = await orders.GetWithItemsAsync(orderId, ct);
        if (order is null || order.UserId != userId)
            return Result.Failure("Order not found.");
        if (!order.CanBeCancelledByCustomer)
            return Result.Failure("This order can no longer be cancelled. Please contact us.");

        return await ChangeStatusAsync(order, OrderStatus.Cancelled, ct);
    }

    public async Task<PagedResult<OrderSummaryDto>> SearchAsync(OrderSearchQuery query, CancellationToken ct = default)
    {
        var page = await orders.SearchAsync(query, ct);
        return page.Map(o => o.ToSummary());
    }

    public async Task<OrderDetailsDto?> GetDetailsAsync(int orderId, CancellationToken ct = default)
    {
        var order = await orders.GetWithItemsAsync(orderId, ct);
        return order?.ToDetails();
    }

    public async Task<Result> UpdateStatusAsync(int orderId, OrderStatus newStatus, CancellationToken ct = default)
    {
        var order = await orders.GetWithItemsAsync(orderId, ct);
        return order is null
            ? Result.Failure("Order not found.")
            : await ChangeStatusAsync(order, newStatus, ct);
    }

    private async Task<Result> ChangeStatusAsync(Order order, OrderStatus newStatus, CancellationToken ct)
    {
        try
        {
            if (newStatus == OrderStatus.Paid)
                order.MarkPaid("manual-confirmation");
            else
                order.ChangeStatus(newStatus);

            if (newStatus == OrderStatus.Cancelled)
                await RestockAsync(order, ct);

            await orders.SaveChangesAsync(ct);
            logger.LogInformation("Order {OrderNumber} moved to {Status}", order.OrderNumber, newStatus);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    /// <summary>Returns the reserved units to stock. Products deleted since ordering are skipped.</summary>
    private async Task RestockAsync(Order order, CancellationToken ct)
    {
        var stillExisting = await products.GetByIdsAsync(order.Items.Select(i => i.ProductId), ct);
        foreach (var item in order.Items)
            stillExisting.FirstOrDefault(p => p.Id == item.ProductId)?.IncreaseStock(item.Quantity);
    }
}
