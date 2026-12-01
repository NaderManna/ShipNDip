using Microsoft.Extensions.Logging;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Cart;
using ShipNDip.Application.Features.Pricing;
using ShipNDip.Application.Features.Shipping;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;
using ShipNDip.Domain.ValueObjects;

namespace ShipNDip.Application.Features.Checkout;

public interface ICheckoutService
{
    Task<CheckoutSummaryDto> GetSummaryAsync(string buyerId, int? shippingMethodId, string? couponCode,
        CancellationToken ct = default);

    /// <summary>Turns the user's cart into a pending order, reserving stock and the coupon.</summary>
    Task<Result<PlacedOrderDto>> PlaceOrderAsync(string userId, string email, PlaceOrderDto dto,
        CancellationToken ct = default);

    /// <summary>Creates a payment session and returns the URL to send the customer to.</summary>
    Task<Result<string>> StartPaymentAsync(int orderId, string userId, string successUrl, string cancelUrl,
        CancellationToken ct = default);

    Task<Result<string>> ConfirmPaymentAsync(int orderId, string userId, string sessionId,
        CancellationToken ct = default);

    string PaymentProviderName { get; }
    bool IsPaymentTestMode { get; }
}

public sealed class CheckoutService(
    ICartService cartService,
    IShippingService shippingService,
    ICartRepository carts,
    IShippingMethodRepository shippingMethods,
    ICouponRepository coupons,
    IOrderRepository orders,
    IPriceCalculator priceCalculator,
    IOrderNumberGenerator orderNumberGenerator,
    IPaymentGateway paymentGateway,
    IDateTimeProvider clock,
    ILogger<CheckoutService> logger) : ICheckoutService
{
    public string PaymentProviderName => paymentGateway.DisplayName;
    public bool IsPaymentTestMode => paymentGateway.IsTestMode;

    public async Task<CheckoutSummaryDto> GetSummaryAsync(string buyerId, int? shippingMethodId, string? couponCode,
        CancellationToken ct = default)
    {
        var cart = await cartService.GetCartAsync(buyerId, ct);

        var (coupon, couponError) = await ResolveCouponAsync(couponCode, cart.Subtotal, ct);
        var withoutShipping = priceCalculator.Calculate(cart.Subtotal, coupon, null);
        var options = await shippingService.GetOptionsAsync(cart.Subtotal - withoutShipping.Discount, ct);

        var selectedId = options.Any(o => o.Id == shippingMethodId) ? shippingMethodId : options.FirstOrDefault()?.Id;
        var method = selectedId is null ? null : await shippingMethods.GetByIdAsync(selectedId.Value, ct);
        var totals = priceCalculator.Calculate(cart.Subtotal, coupon, method);

        return new CheckoutSummaryDto(cart, options, selectedId, coupon?.Code, couponError, totals);
    }

    public async Task<Result<PlacedOrderDto>> PlaceOrderAsync(string userId, string email, PlaceOrderDto dto,
        CancellationToken ct = default)
    {
        var cart = await carts.GetByBuyerIdAsync(userId, ct);
        if (cart is null || cart.Items.Count == 0)
            return Result<PlacedOrderDto>.Failure("Your cart is empty.");

        foreach (var item in cart.Items)
        {
            if (item.Product is null || !item.Product.IsActive)
                return Result<PlacedOrderDto>.Failure("An item in your cart is no longer available. Please review your cart.");
            if (item.Quantity > item.Product.StockQuantity)
                return Result<PlacedOrderDto>.Failure(
                    $"Only {item.Product.StockQuantity} unit(s) of '{item.Product.Name}' are left. Please update your cart.");
        }

        var method = await shippingMethods.GetByIdAsync(dto.ShippingMethodId, ct);
        if (method is null || !method.IsActive)
            return Result<PlacedOrderDto>.Failure("Please choose a valid shipping method.");

        var subtotal = Money.Round(cart.Items.Sum(i => i.Product!.Price * i.Quantity));
        var (coupon, couponError) = await ResolveCouponAsync(dto.CouponCode, subtotal, ct);
        if (couponError is not null)
            return Result<PlacedOrderDto>.Failure(couponError);

        var totals = priceCalculator.Calculate(subtotal, coupon, method);

        try
        {
            var address = new Address(dto.Address.FullName, dto.Address.PhoneNumber, dto.Address.AddressLine1,
                dto.Address.AddressLine2, dto.Address.City, dto.Address.PostalCode);

            var orderItems = cart.Items
                .Select(i => new OrderItem(i.ProductId, i.Product!.Name, i.Product.ImageUrl, i.Product.Price, i.Quantity))
                .ToList();

            var order = new Order(orderNumberGenerator.Generate(), userId, email, address, method.Name,
                totals.Shipping, coupon?.Code, totals.Discount, orderItems);

            // Reserve stock now so two customers cannot buy the last unit at the same time.
            foreach (var item in cart.Items)
                item.Product!.DecreaseStock(item.Quantity);

            coupon?.RegisterUsage();
            cart.Clear();

            await orders.AddAsync(order, ct);
            await orders.SaveChangesAsync(ct); // one SaveChanges = one transaction for order, stock, coupon and cart

            logger.LogInformation("Order {OrderNumber} placed by {UserId} for {Total} JOD",
                order.OrderNumber, userId, order.Total);

            return Result<PlacedOrderDto>.Success(new PlacedOrderDto(order.Id, order.OrderNumber, order.Total));
        }
        catch (DomainException ex)
        {
            return Result<PlacedOrderDto>.Failure(ex.Message);
        }
    }

    public async Task<Result<string>> StartPaymentAsync(int orderId, string userId, string successUrl, string cancelUrl,
        CancellationToken ct = default)
    {
        var order = await orders.GetByIdAsync(orderId, ct);
        if (order is null || order.UserId != userId)
            return Result<string>.Failure("Order not found.");
        if (order.Status != OrderStatus.Pending || order.PaymentStatus != PaymentStatus.Unpaid)
            return Result<string>.Failure("This order is not awaiting payment.");

        var session = await paymentGateway.CreateSessionAsync(new PaymentRequest(
            order.Id, order.OrderNumber, order.Total, Money.CurrencyCode, order.CustomerEmail, successUrl, cancelUrl), ct);

        logger.LogInformation("Payment session {SessionId} created for order {OrderNumber}", session.SessionId, order.OrderNumber);
        return Result<string>.Success(session.RedirectUrl);
    }

    public async Task<Result<string>> ConfirmPaymentAsync(int orderId, string userId, string sessionId,
        CancellationToken ct = default)
    {
        var order = await orders.GetByIdAsync(orderId, ct);
        if (order is null || order.UserId != userId)
            return Result<string>.Failure("Order not found.");

        var verification = await paymentGateway.VerifyAsync(sessionId, ct);
        if (!verification.IsPaid || (verification.OrderId is not null && verification.OrderId != orderId))
        {
            logger.LogWarning("Payment verification failed for order {OrderNumber}, session {SessionId}",
                order.OrderNumber, sessionId);
            return Result<string>.Failure("We could not confirm your payment. Your order is saved; you can try paying again.");
        }

        try
        {
            order.MarkPaid(verification.PaymentReference ?? sessionId);
            await orders.SaveChangesAsync(ct);
            logger.LogInformation("Order {OrderNumber} marked as paid", order.OrderNumber);
            return Result<string>.Success(order.OrderNumber);
        }
        catch (DomainException ex)
        {
            return Result<string>.Failure(ex.Message);
        }
    }

    private async Task<(Coupon? Coupon, string? Error)> ResolveCouponAsync(string? code, decimal subtotal,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code))
            return (null, null);

        var coupon = await coupons.GetByCodeAsync(code.Trim().ToUpperInvariant(), ct);
        if (coupon is null)
            return (null, "This coupon code is not valid.");

        var reason = coupon.GetIneligibilityReason(subtotal, clock.UtcNow);
        return reason is null ? (coupon, null) : (null, reason);
    }
}
