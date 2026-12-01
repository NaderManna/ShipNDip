using Microsoft.EntityFrameworkCore;
using ShipNDip.Application.Common.Interfaces.Repositories;
using ShipNDip.Domain.Common;

namespace ShipNDip.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of the generic repository. Specific repositories inherit from it.</summary>
public class Repository<T>(ApplicationDbContext context) : IRepository<T> where T : BaseEntity
{
    protected ApplicationDbContext Context { get; } = context;
    protected DbSet<T> Set => Context.Set<T>();

    public virtual Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<T>> ListAllAsync(CancellationToken ct = default) =>
        await Set.ToListAsync(ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await Set.AddAsync(entity, ct);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Context.SaveChangesAsync(ct);
}
