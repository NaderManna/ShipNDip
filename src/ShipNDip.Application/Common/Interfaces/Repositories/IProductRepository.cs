using ShipNDip.Application.Features.Catalog;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> SearchAsync(ProductQuery query, CancellationToken ct = default);
    Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<Product?> GetWithCategoryAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetFeaturedAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetRelatedAsync(int categoryId, int excludeProductId, int count, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> GetLowStockAsync(int threshold, int count, CancellationToken ct = default);
    Task<bool> SlugExistsAsync(string slug, int? excludeProductId = null, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
}
