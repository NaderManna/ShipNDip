using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface IWishlistRepository : IRepository<WishlistItem>
{
    Task<IReadOnlyList<WishlistItem>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task<WishlistItem?> GetAsync(string userId, int productId, CancellationToken ct = default);
    Task<IReadOnlyList<int>> GetProductIdsAsync(string userId, CancellationToken ct = default);
}
