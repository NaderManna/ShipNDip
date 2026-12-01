using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Reviews;

namespace ShipNDip.Application.Features.Catalog;

public sealed class CatalogService(IProductRepository products, IReviewRepository reviews) : ICatalogService
{
    private const int RelatedProductsCount = 4;

    public async Task<PagedResult<ProductSummaryDto>> SearchAsync(ProductQuery query, CancellationToken ct = default)
    {
        var page = await products.SearchAsync(query, ct);
        var ratings = await reviews.GetRatingSummariesAsync(page.Items.Select(p => p.Id), ct);
        return page.Map(p => p.ToSummary(ratings));
    }

    public async Task<IReadOnlyList<ProductSummaryDto>> GetFeaturedAsync(int count, CancellationToken ct = default)
    {
        var featured = await products.GetFeaturedAsync(count, ct);
        var ratings = await reviews.GetRatingSummariesAsync(featured.Select(p => p.Id), ct);
        return featured.Select(p => p.ToSummary(ratings)).ToList();
    }

    public async Task<ProductDetailsDto?> GetDetailsAsync(string slug, CancellationToken ct = default)
    {
        var product = await products.GetBySlugAsync(slug, ct);
        if (product is null || !product.IsActive)
            return null;

        var related = await products.GetRelatedAsync(product.CategoryId, product.Id, RelatedProductsCount, ct);
        var ratings = await reviews.GetRatingSummariesAsync(related.Select(p => p.Id).Append(product.Id), ct);
        var productReviews = await reviews.GetApprovedForProductAsync(product.Id, ct);

        return new ProductDetailsDto(
            product.ToSummary(ratings),
            product.Description,
            product.Category?.Slug ?? string.Empty,
            productReviews.Select(r => r.ToDto()).ToList(),
            related.Select(p => p.ToSummary(ratings)).ToList());
    }
}
