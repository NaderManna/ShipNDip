using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Wishlist;

public interface IWishlistService
{
    Task<IReadOnlyList<ProductSummaryDto>> GetAsync(string userId, CancellationToken ct = default);
    Task<IReadOnlySet<int>> GetProductIdsAsync(string userId, CancellationToken ct = default);

    /// <summary>Adds the product if it is not saved yet, otherwise removes it. Returns true when it was added.</summary>
    Task<Result<bool>> ToggleAsync(string userId, int productId, CancellationToken ct = default);
}

public sealed class WishlistService(
    IWishlistRepository wishlist,
    IProductRepository products,
    IReviewRepository reviews) : IWishlistService
{
    public async Task<IReadOnlyList<ProductSummaryDto>> GetAsync(string userId, CancellationToken ct = default)
    {
        var items = await wishlist.GetForUserAsync(userId, ct);
        var saved = items.Where(i => i.Product is { IsActive: true }).Select(i => i.Product!).ToList();
        var ratings = await reviews.GetRatingSummariesAsync(saved.Select(p => p.Id), ct);
        return saved.Select(p => p.ToSummary(ratings)).ToList();
    }

    public async Task<IReadOnlySet<int>> GetProductIdsAsync(string userId, CancellationToken ct = default) =>
        (await wishlist.GetProductIdsAsync(userId, ct)).ToHashSet();

    public async Task<Result<bool>> ToggleAsync(string userId, int productId, CancellationToken ct = default)
    {
        var existing = await wishlist.GetAsync(userId, productId, ct);
        if (existing is not null)
        {
            wishlist.Remove(existing);
            await wishlist.SaveChangesAsync(ct);
            return Result<bool>.Success(false);
        }

        var product = await products.GetByIdAsync(productId, ct);
        if (product is null || !product.IsActive)
            return Result<bool>.Failure("This product is not available.");

        await wishlist.AddAsync(new WishlistItem(userId, productId), ct);
        await wishlist.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }
}
