using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface ICartRepository : IRepository<Cart>
{
    /// <summary>Loads the cart with its items and their products.</summary>
    Task<Cart?> GetByBuyerIdAsync(string buyerId, CancellationToken ct = default);
}
