using ShipNDip.Application.Common;

namespace ShipNDip.Application.Features.Catalog;

/// <summary>Read-only product browsing for the storefront.</summary>
public interface ICatalogService
{
    Task<PagedResult<ProductSummaryDto>> SearchAsync(ProductQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<ProductSummaryDto>> GetFeaturedAsync(int count, CancellationToken ct = default);
    Task<ProductDetailsDto?> GetDetailsAsync(string slug, CancellationToken ct = default);
}
