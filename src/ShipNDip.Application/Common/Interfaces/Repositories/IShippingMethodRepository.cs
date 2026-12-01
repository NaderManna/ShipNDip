using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface IShippingMethodRepository : IRepository<ShippingMethod>
{
    Task<IReadOnlyList<ShippingMethod>> GetOrderedAsync(bool activeOnly, CancellationToken ct = default);
}
