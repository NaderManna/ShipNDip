using ShipNDip.Application.Features.Categories;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<CategoryDto>> ListWithProductCountsAsync(CancellationToken ct = default);
    Task<bool> SlugExistsAsync(string slug, int? excludeCategoryId = null, CancellationToken ct = default);
    Task<bool> HasProductsAsync(int categoryId, CancellationToken ct = default);
}
