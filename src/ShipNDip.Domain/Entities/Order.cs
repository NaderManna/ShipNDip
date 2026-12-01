using ShipNDip.Domain.Common;
using ShipNDip.Domain.Enums;
using ShipNDip.Domain.ValueObjects;

namespace ShipNDip.Domain.Entities;

public class Order : BaseEntity
{
    /// <summary>Which status an order may move to from each status.</summary>
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Processing, OrderStatus.Cancelled],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    private readonly List<OrderItem> _items = [];

    private Order() { }

    public Order(string orderNumber, string userId, string customerEmail, Address shippingAddress,
        string shippingMethodName, decimal shippingCost, string? couponCode, decimal discountAmount,
        IEnumerable<OrderItem> items)
    {
        OrderNumber = Guard.NotEmpty(orderNumber, nameof(OrderNumber));
        UserId = Guard.NotEmpty(userId, nameof(UserId));
        CustomerEmail = Guard.NotEmpty(customerEmail, nameof(CustomerEmail));
        ShippingAddress = shippingAddress;
        ShippingMethodName = Guard.NotEmpty(shippingMethodName, nameof(ShippingMethodName));

        _items.AddRange(items);
        if (_items.Count == 0)
            throw new DomainException("An order must contain at least one item.");

        Subtotal = Money.Round(_items.Sum(i => i.LineTotal));
        DiscountAmount = Money.Round(Math.Min(Guard.NotNegative(discountAmount, nameof(DiscountAmount)), Subtotal));
        ShippingCost = Money.Round(Guard.NotNegative(shippingCost, nameof(ShippingCost)));
        Total = Money.Round(Subtotal - DiscountAmount + ShippingCost);
        CouponCode = couponCode;
        Status = OrderStatus.Pending;
        PaymentStatus = PaymentStatus.Unpaid;
    }

    public string OrderNumber { get; private set; } = string.Empty;
    public string UserId { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public Address ShippingAddress { get; private set; } = null!;
    public string ShippingMethodName { get; private set; } = string.Empty;

    public decimal Subtotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal ShippingCost { get; private set; }
    public decimal Total { get; private set; }
    public string? CouponCode { get; private set; }

    public OrderStatus Status { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public string? PaymentReference { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items;

    public bool CanBeCancelledByCustomer => Status == OrderStatus.Pending;

    public IReadOnlyList<OrderStatus> NextAllowedStatuses => AllowedTransitions[Status];

    public void MarkPaid(string paymentReference)
    {
        if (PaymentStatus == PaymentStatus.Paid) return; // idempotent: confirming twice is harmless
        ChangeStatus(OrderStatus.Paid);
        PaymentStatus = PaymentStatus.Paid;
        PaymentReference = paymentReference;
        PaidAtUtc = DateTime.UtcNow;
    }

    public void ChangeStatus(OrderStatus newStatus)
    {
        if (!AllowedTransitions[Status].Contains(newStatus))
            throw new DomainException($"An order cannot move from {Status} to {newStatus}.");

        Status = newStatus;
        if (newStatus == OrderStatus.Cancelled && PaymentStatus == PaymentStatus.Paid)
            PaymentStatus = PaymentStatus.Refunded;
        MarkUpdated();
    }
}

/// <summary>
/// A snapshot of a product at the moment it was ordered. Name and price are copied so that
/// later product edits (or deletion) never change historical orders.
/// </summary>
public class OrderItem : BaseEntity
{
    private OrderItem() { }

    public OrderItem(int productId, string productName, string? imageUrl, decimal unitPrice, int quantity)
    {
        ProductId = productId;
        ProductName = Guard.NotEmpty(productName, nameof(ProductName));
        ImageUrl = imageUrl;
        UnitPrice = Money.Round(Guard.NotNegative(unitPrice, nameof(UnitPrice)));
        Quantity = Guard.Positive(quantity, nameof(Quantity));
    }

    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string? ImageUrl { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    public decimal LineTotal => Money.Round(UnitPrice * Quantity);
}
