using ShipNDip.Domain.Common;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Domain.Entities;

public class Coupon : BaseEntity
{
    private Coupon() { }

    public Coupon(string code, string? description, DiscountType type, decimal value,
        decimal? minimumOrderAmount, DateTime? expiresAtUtc, int? usageLimit, bool isActive = true)
    {
        Update(code, description, type, value, minimumOrderAmount, expiresAtUtc, usageLimit, isActive);
    }

    public string Code { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DiscountType Type { get; private set; }

    /// <summary>A percentage (0-100) or a fixed amount in JOD, depending on <see cref="Type"/>.</summary>
    public decimal Value { get; private set; }

    public decimal? MinimumOrderAmount { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }
    public int? UsageLimit { get; private set; }
    public int TimesUsed { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string code, string? description, DiscountType type, decimal value,
        decimal? minimumOrderAmount, DateTime? expiresAtUtc, int? usageLimit, bool isActive)
    {
        if (value <= 0)
            throw new DomainException("Discount value must be greater than zero.");
        if (type == DiscountType.Percentage && value > 100)
            throw new DomainException("A percentage discount cannot exceed 100%.");

        Code = Guard.NotEmpty(code, nameof(Code)).ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Type = type;
        Value = type == DiscountType.FixedAmount ? Money.Round(value) : value;
        MinimumOrderAmount = minimumOrderAmount;
        ExpiresAtUtc = expiresAtUtc;
        UsageLimit = usageLimit;
        IsActive = isActive;
        MarkUpdated();
    }

    /// <summary>Returns why the coupon cannot be used, or <c>null</c> when it can.</summary>
    public string? GetIneligibilityReason(decimal subtotal, DateTime nowUtc)
    {
        if (!IsActive) return "This coupon is no longer active.";
        if (ExpiresAtUtc.HasValue && ExpiresAtUtc.Value < nowUtc) return "This coupon has expired.";
        if (UsageLimit.HasValue && TimesUsed >= UsageLimit.Value) return "This coupon has reached its usage limit.";
        if (MinimumOrderAmount.HasValue && subtotal < MinimumOrderAmount.Value)
            return $"This coupon requires a minimum order of {MinimumOrderAmount.Value:0.000} JD.";
        return null;
    }

    public void RegisterUsage()
    {
        TimesUsed++;
        MarkUpdated();
    }
}
