using ShipNDip.Domain.Common;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

/// <summary>
/// Generic data access for one entity type. Specific repositories extend this with their own queries.
/// All repositories in a request share the same database context, so <see cref="SaveChangesAsync"/>
/// commits every pending change made during that request in one transaction.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> ListAllAsync(CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
