namespace ShipNDip.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the system clock, so time-based rules (coupon expiry, order numbers)
/// do not depend directly on <see cref="DateTime.UtcNow"/>.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
