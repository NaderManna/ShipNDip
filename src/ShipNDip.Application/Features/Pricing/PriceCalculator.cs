using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Pricing;

public sealed record PriceBreakdown(decimal Subtotal, decimal Discount, decimal Shipping, decimal Total);

/// <summary>Single place that turns a subtotal, coupon and shipping method into order totals.</summary>
public interface IPriceCalculator
{
    PriceBreakdown Calculate(decimal subtotal, Coupon? coupon, ShippingMethod? shippingMethod);
}

public sealed class PriceCalculator(IDiscountCalculator discountCalculator) : IPriceCalculator
{
    public PriceBreakdown Calculate(decimal subtotal, Coupon? coupon, ShippingMethod? shippingMethod)
    {
        var discount = coupon is null ? 0m : discountCalculator.Calculate(coupon, subtotal);
        var afterDiscount = subtotal - discount;

        // Free-shipping thresholds are checked against the amount the customer actually pays for goods.
        var shipping = shippingMethod?.CalculateCost(afterDiscount) ?? 0m;

        return new PriceBreakdown(
            Money.Round(subtotal),
            Money.Round(discount),
            Money.Round(shipping),
            Money.Round(afterDiscount + shipping));
    }
}
