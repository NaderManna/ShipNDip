using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Reviews;

public sealed record RatingSummary(double Average, int Count);

public sealed record ReviewDto(int Id, string AuthorName, int Rating, string Title, string Comment, DateTime CreatedAtUtc);

public sealed record AdminReviewDto(
    int Id,
    string ProductName,
    string ProductSlug,
    string AuthorName,
    int Rating,
    string Title,
    string Comment,
    bool IsApproved,
    DateTime CreatedAtUtc);

public sealed record CreateReviewDto(int ProductId, int Rating, string Title, string Comment);

public sealed record ReviewEligibility(bool CanReview, string? Reason)
{
    public static readonly ReviewEligibility Allowed = new(true, null);
}

internal static class ReviewMappings
{
    public static ReviewDto ToDto(this Review r) =>
        new(r.Id, r.AuthorName, r.Rating, r.Title, r.Comment, r.CreatedAtUtc);
}

public interface IReviewService
{
    Task<ReviewEligibility> GetEligibilityAsync(string userId, int productId, CancellationToken ct = default);
    Task<Result> AddAsync(string userId, string authorName, CreateReviewDto dto, CancellationToken ct = default);

    Task<PagedResult<AdminReviewDto>> SearchAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Result> SetApprovalAsync(int reviewId, bool isApproved, CancellationToken ct = default);
    Task<Result> DeleteAsync(int reviewId, CancellationToken ct = default);
}

/// <summary>Only verified buyers may review a product, and only once.</summary>
public sealed class ReviewService(IReviewRepository reviews, IOrderRepository orders) : IReviewService
{
    public async Task<ReviewEligibility> GetEligibilityAsync(string userId, int productId, CancellationToken ct = default)
    {
        if (await reviews.HasReviewedAsync(userId, productId, ct))
            return new ReviewEligibility(false, "You have already reviewed this product. Thank you!");
        if (!await orders.HasPurchasedAsync(userId, productId, ct))
            return new ReviewEligibility(false, "Only customers who bought this product can review it.");
        return ReviewEligibility.Allowed;
    }

    public async Task<Result> AddAsync(string userId, string authorName, CreateReviewDto dto, CancellationToken ct = default)
    {
        var eligibility = await GetEligibilityAsync(userId, dto.ProductId, ct);
        if (!eligibility.CanReview)
            return Result.Failure(eligibility.Reason!);

        try
        {
            await reviews.AddAsync(new Review(dto.ProductId, userId, authorName, dto.Rating, dto.Title, dto.Comment), ct);
            await reviews.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public async Task<PagedResult<AdminReviewDto>> SearchAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var result = await reviews.SearchAsync(page, pageSize, ct);
        return result.Map(r => new AdminReviewDto(r.Id, r.Product?.Name ?? "(deleted product)", r.Product?.Slug ?? "",
            r.AuthorName, r.Rating, r.Title, r.Comment, r.IsApproved, r.CreatedAtUtc));
    }

    public async Task<Result> SetApprovalAsync(int reviewId, bool isApproved, CancellationToken ct = default)
    {
        var review = await reviews.GetByIdAsync(reviewId, ct);
        if (review is null)
            return Result.Failure("Review not found.");

        review.SetApproval(isApproved);
        await reviews.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int reviewId, CancellationToken ct = default)
    {
        var review = await reviews.GetByIdAsync(reviewId, ct);
        if (review is null)
            return Result.Failure("Review not found.");

        reviews.Remove(review);
        await reviews.SaveChangesAsync(ct);
        return Result.Success();
    }
}
