using Microsoft.EntityFrameworkCore;
using ShipNDip.Application.Common;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Application.Features.Categories;
using ShipNDip.Application.Features.Reviews;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(ApplicationDbContext context) : Repository<Category>(context), ICategoryRepository
{
    public async Task<IReadOnlyList<CategoryDto>> ListWithProductCountsAsync(CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Description, c.Products.Count(p => p.IsActive)))
            .ToListAsync(ct);

    public Task<bool> SlugExistsAsync(string slug, int? excludeCategoryId = null, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.Slug == slug && c.Id != excludeCategoryId, ct);

    public Task<bool> HasProductsAsync(int categoryId, CancellationToken ct = default) =>
        Context.Products.AnyAsync(p => p.CategoryId == categoryId, ct);
}

public sealed class CartRepository(ApplicationDbContext context) : Repository<Cart>(context), ICartRepository
{
    public Task<Cart?> GetByBuyerIdAsync(string buyerId, CancellationToken ct = default) =>
        Set.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.BuyerId == buyerId, ct);
}

public sealed class CouponRepository(ApplicationDbContext context) : Repository<Coupon>(context), ICouponRepository
{
    public Task<Coupon?> GetByCodeAsync(string code, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(c => c.Code == code, ct);

    public Task<bool> CodeExistsAsync(string code, int? excludeCouponId = null, CancellationToken ct = default) =>
        Set.AnyAsync(c => c.Code == code && c.Id != excludeCouponId, ct);
}

public sealed class ShippingMethodRepository(ApplicationDbContext context)
    : Repository<ShippingMethod>(context), IShippingMethodRepository
{
    public async Task<IReadOnlyList<ShippingMethod>> GetOrderedAsync(bool activeOnly, CancellationToken ct = default) =>
        await Set.Where(m => !activeOnly || m.IsActive)
            .OrderBy(m => m.DisplayOrder).ThenBy(m => m.Cost)
            .ToListAsync(ct);
}

public sealed class ReviewRepository(ApplicationDbContext context) : Repository<Review>(context), IReviewRepository
{
    public async Task<IReadOnlyList<Review>> GetApprovedForProductAsync(int productId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(r => r.ProductId == productId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, RatingSummary>> GetRatingSummariesAsync(IEnumerable<int> productIds,
        CancellationToken ct = default)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<int, RatingSummary>();

        return await Set.AsNoTracking()
            .Where(r => r.IsApproved && ids.Contains(r.ProductId))
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Average = g.Average(r => (double)r.Rating), Count = g.Count() })
            .ToDictionaryAsync(x => x.ProductId, x => new RatingSummary(x.Average, x.Count), ct);
    }

    public Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken ct = default) =>
        Set.AnyAsync(r => r.UserId == userId && r.ProductId == productId, ct);

    public async Task<PagedResult<Review>> SearchAsync(int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var total = await Set.CountAsync(ct);
        var items = await Set.AsNoTracking().Include(r => r.Product)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<Review>(items, total, page, pageSize);
    }
}

public sealed class WishlistRepository(ApplicationDbContext context) : Repository<WishlistItem>(context), IWishlistRepository
{
    public async Task<IReadOnlyList<WishlistItem>> GetForUserAsync(string userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Include(w => w.Product).ThenInclude(p => p!.Category)
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAtUtc)
            .ToListAsync(ct);

    public Task<WishlistItem?> GetAsync(string userId, int productId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId, ct);

    public async Task<IReadOnlyList<int>> GetProductIdsAsync(string userId, CancellationToken ct = default) =>
        await Set.Where(w => w.UserId == userId).Select(w => w.ProductId).ToListAsync(ct);
}
