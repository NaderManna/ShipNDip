using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Features.Pricing;

/// <summary>
/// One way of calculating a coupon discount (Strategy pattern).
/// To support a new coupon type, add a new class implementing this interface and register it;
/// no existing code has to change (Open/Closed Principle).
/// </summary>
public interface IDiscountStrategy
{
    DiscountType Type { get; }
    decimal Calculate(decimal subtotal, decimal couponValue);
}

public sealed class PercentageDiscountStrategy : IDiscountStrategy
{
    public DiscountType Type => DiscountType.Percentage;

    public decimal Calculate(decimal subtotal, decimal couponValue) =>
        Money.Round(subtotal * couponValue / 100m);
}

public sealed class FixedAmountDiscountStrategy : IDiscountStrategy
{
    public DiscountType Type => DiscountType.FixedAmount;

    public decimal Calculate(decimal subtotal, decimal couponValue) =>
        Money.Round(Math.Min(couponValue, subtotal));
}

public interface IDiscountCalculator
{
    decimal Calculate(Coupon coupon, decimal subtotal);
}

/// <summary>Picks the matching strategy for a coupon's type. Strategies are injected via DI.</summary>
public sealed class DiscountCalculator(IEnumerable<IDiscountStrategy> strategies) : IDiscountCalculator
{
    private readonly IReadOnlyDictionary<DiscountType, IDiscountStrategy> _strategies =
        strategies.ToDictionary(s => s.Type);

    public decimal Calculate(Coupon coupon, decimal subtotal)
    {
        if (!_strategies.TryGetValue(coupon.Type, out var strategy))
            throw new InvalidOperationException($"No discount strategy is registered for {coupon.Type}.");

        return Math.Min(strategy.Calculate(subtotal, coupon.Value), subtotal);
    }
}
