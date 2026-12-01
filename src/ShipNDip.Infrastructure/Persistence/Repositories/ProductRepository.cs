using Microsoft.EntityFrameworkCore;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Catalog;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(ApplicationDbContext context) : Repository<Product>(context), IProductRepository
{
    private const int MaxPageSize = 48;

    public async Task<PagedResult<Product>> SearchAsync(ProductQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var products = Set.AsNoTracking().Include(p => p.Category).AsQueryable();

        if (!query.IncludeInactive)
            products = products.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            products = products.Where(p =>
                p.Name.Contains(term) || p.Description.Contains(term) || p.Category!.Name.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.CategorySlug))
            products = products.Where(p => p.Category!.Slug == query.CategorySlug);
        if (query.CategoryId.HasValue)
            products = products.Where(p => p.CategoryId == query.CategoryId);
        if (query.MinPrice.HasValue)
            products = products.Where(p => p.Price >= query.MinPrice);
        if (query.MaxPrice.HasValue)
            products = products.Where(p => p.Price <= query.MaxPrice);
        if (query.InStockOnly)
            products = products.Where(p => p.StockQuantity > 0);
        if (query.OnSaleOnly)
            products = products.Where(p => p.CompareAtPrice != null && p.CompareAtPrice > p.Price);

        products = query.Sort switch
        {
            ProductSort.PriceLowToHigh => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSort.PriceHighToLow => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSort.NameAToZ => products.OrderBy(p => p.Name),
            _ => products.OrderByDescending(p => p.CreatedAtUtc).ThenByDescending(p => p.Id)
        };

        var total = await products.CountAsync(ct);
        var items = await products.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Product>(items, total, page, pageSize);
    }

    public Task<Product?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        Set.AsNoTracking().Include(p => p.Category).FirstOrDefaultAsync(p => p.Slug == slug, ct);

    public Task<Product?> GetWithCategoryAsync(int id, CancellationToken ct = default) =>
        Set.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetFeaturedAsync(int count, CancellationToken ct = default) =>
        await Set.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Take(count)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetRelatedAsync(int categoryId, int excludeProductId, int count,
        CancellationToken ct = default) =>
        await Set.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.CategoryId == categoryId && p.Id != excludeProductId)
            .OrderByDescending(p => p.StockQuantity > 0)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Take(count)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return await Set.Where(p => idList.Contains(p.Id)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetLowStockAsync(int threshold, int count, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(p => p.IsActive && p.StockQuantity <= threshold)
            .OrderBy(p => p.StockQuantity)
            .Take(count)
            .ToListAsync(ct);

    public Task<bool> SlugExistsAsync(string slug, int? excludeProductId = null, CancellationToken ct = default) =>
        Set.AnyAsync(p => p.Slug == slug && p.Id != excludeProductId, ct);

    public Task<int> CountAsync(CancellationToken ct = default) => Set.CountAsync(ct);
}
