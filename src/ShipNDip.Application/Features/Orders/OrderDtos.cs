using ShipNDip.Application.Features.Checkout;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Features.Orders;

public sealed record OrderSearchQuery
{
    public OrderStatus? Status { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 15;
}

public sealed record OrderSummaryDto(
    int Id,
    string OrderNumber,
    DateTime CreatedAtUtc,
    string CustomerName,
    string CustomerEmail,
    OrderStatus Status,
    PaymentStatus PaymentStatus,
    int ItemCount,
    decimal Total);

public sealed record OrderItemDto(int ProductId, string ProductName, string? ImageUrl, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record OrderDetailsDto(
    OrderSummaryDto Summary,
    ShippingAddressDto ShippingAddress,
    string ShippingMethodName,
    IReadOnlyList<OrderItemDto> Items,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal ShippingCost,
    string? CouponCode,
    string? PaymentReference,
    DateTime? PaidAtUtc,
    bool CanBeCancelledByCustomer,
    IReadOnlyList<OrderStatus> NextAllowedStatuses);

internal static class OrderMappings
{
    public static OrderSummaryDto ToSummary(this Order o) => new(
        o.Id, o.OrderNumber, o.CreatedAtUtc, o.ShippingAddress.FullName, o.CustomerEmail,
        o.Status, o.PaymentStatus, o.Items.Sum(i => i.Quantity), o.Total);

    public static OrderDetailsDto ToDetails(this Order o) => new(
        o.ToSummary(),
        new ShippingAddressDto(o.ShippingAddress.FullName, o.ShippingAddress.PhoneNumber, o.ShippingAddress.AddressLine1,
            o.ShippingAddress.AddressLine2, o.ShippingAddress.City, o.ShippingAddress.PostalCode),
        o.ShippingMethodName,
        o.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.ImageUrl, i.UnitPrice, i.Quantity, i.LineTotal)).ToList(),
        o.Subtotal,
        o.DiscountAmount,
        o.ShippingCost,
        o.CouponCode,
        o.PaymentReference,
        o.PaidAtUtc,
        o.CanBeCancelledByCustomer,
        o.NextAllowedStatuses);
}
