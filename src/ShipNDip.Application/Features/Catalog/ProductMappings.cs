using ShipNDip.Application.Features.Reviews;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Features.Catalog;

internal static class ProductMappings
{
    public static ProductSummaryDto ToSummary(this Product product, IReadOnlyDictionary<int, RatingSummary> ratings)
    {
        ratings.TryGetValue(product.Id, out var rating);
        return new ProductSummaryDto(
            product.Id,
            product.Name,
            product.Slug,
            product.Price,
            product.CompareAtPrice,
            product.ImageUrl,
            product.Category?.Name ?? string.Empty,
            product.StockQuantity,
            product.IsActive,
            product.IsFeatured,
            rating?.Average ?? 0,
            rating?.Count ?? 0);
    }
}
