using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Pricing;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;
using ShipNDip.Domain.Enums;

namespace ShipNDip.Application.Features.Coupons;

public sealed record CouponDto(
    int Id,
    string Code,
    string? Description,
    DiscountType Type,
    decimal Value,
    decimal? MinimumOrderAmount,
    DateTime? ExpiresAtUtc,
    int? UsageLimit,
    int TimesUsed,
    bool IsActive,
    bool IsExpired);

public sealed record CouponUpsertDto(
    string Code,
    string? Description,
    DiscountType Type,
    decimal Value,
    decimal? MinimumOrderAmount,
    DateTime? ExpiresAtUtc,
    int? UsageLimit,
    bool IsActive);

public sealed record AppliedCouponDto(string Code, string? Description, decimal Discount);

public interface ICouponService
{
    /// <summary>Checks a code against the current subtotal and returns the discount it gives.</summary>
    Task<Result<AppliedCouponDto>> ApplyAsync(string code, decimal subtotal, CancellationToken ct = default);

    Task<IReadOnlyList<CouponDto>> GetAllAsync(CancellationToken ct = default);
    Task<CouponUpsertDto?> GetForEditAsync(int couponId, CancellationToken ct = default);
    Task<Result<int>> CreateAsync(CouponUpsertDto dto, CancellationToken ct = default);
    Task<Result> UpdateAsync(int couponId, CouponUpsertDto dto, CancellationToken ct = default);
    Task<Result> DeleteAsync(int couponId, CancellationToken ct = default);
}

public sealed class CouponService(
    ICouponRepository coupons,
    IDiscountCalculator discountCalculator,
    IDateTimeProvider clock) : ICouponService
{
    public async Task<Result<AppliedCouponDto>> ApplyAsync(string code, decimal subtotal, CancellationToken ct = default)
    {
        var coupon = await coupons.GetByCodeAsync(code.Trim().ToUpperInvariant(), ct);
        if (coupon is null)
            return Result<AppliedCouponDto>.Failure("This coupon code is not valid.");

        var reason = coupon.GetIneligibilityReason(subtotal, clock.UtcNow);
        if (reason is not null)
            return Result<AppliedCouponDto>.Failure(reason);

        var discount = discountCalculator.Calculate(coupon, subtotal);
        return Result<AppliedCouponDto>.Success(new AppliedCouponDto(coupon.Code, coupon.Description, discount));
    }

    public async Task<IReadOnlyList<CouponDto>> GetAllAsync(CancellationToken ct = default)
    {
        var now = clock.UtcNow;
        var all = await coupons.ListAllAsync(ct);
        return all
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new CouponDto(c.Id, c.Code, c.Description, c.Type, c.Value, c.MinimumOrderAmount,
                c.ExpiresAtUtc, c.UsageLimit, c.TimesUsed, c.IsActive, c.ExpiresAtUtc < now))
            .ToList();
    }

    public async Task<CouponUpsertDto?> GetForEditAsync(int couponId, CancellationToken ct = default)
    {
        var c = await coupons.GetByIdAsync(couponId, ct);
        return c is null
            ? null
            : new CouponUpsertDto(c.Code, c.Description, c.Type, c.Value, c.MinimumOrderAmount,
                c.ExpiresAtUtc, c.UsageLimit, c.IsActive);
    }

    public async Task<Result<int>> CreateAsync(CouponUpsertDto dto, CancellationToken ct = default)
    {
        if (await coupons.CodeExistsAsync(dto.Code.Trim().ToUpperInvariant(), null, ct))
            return Result<int>.Failure("A coupon with this code already exists.");

        try
        {
            var coupon = new Coupon(dto.Code, dto.Description, dto.Type, dto.Value, dto.MinimumOrderAmount,
                dto.ExpiresAtUtc, dto.UsageLimit, dto.IsActive);
            await coupons.AddAsync(coupon, ct);
            await coupons.SaveChangesAsync(ct);
            return Result<int>.Success(coupon.Id);
        }
        catch (DomainException ex)
        {
            return Result<int>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(int couponId, CouponUpsertDto dto, CancellationToken ct = default)
    {
        var coupon = await coupons.GetByIdAsync(couponId, ct);
        if (coupon is null)
            return Result.Failure("Coupon not found.");
        if (await coupons.CodeExistsAsync(dto.Code.Trim().ToUpperInvariant(), couponId, ct))
            return Result.Failure("A coupon with this code already exists.");

        try
        {
            coupon.Update(dto.Code, dto.Description, dto.Type, dto.Value, dto.MinimumOrderAmount,
                dto.ExpiresAtUtc, dto.UsageLimit, dto.IsActive);
            await coupons.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<Result> DeleteAsync(int couponId, CancellationToken ct = default)
    {
        var coupon = await coupons.GetByIdAsync(couponId, ct);
        if (coupon is null)
            return Result.Failure("Coupon not found.");

        coupons.Remove(coupon);
        await coupons.SaveChangesAsync(ct);
        return Result.Success();
    }
}
