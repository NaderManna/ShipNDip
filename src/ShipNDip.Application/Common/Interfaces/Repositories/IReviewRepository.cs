using ShipNDip.Application.Features.Reviews;
using ShipNDip.Domain.Entities;

namespace ShipNDip.Application.Common.Interfaces.Repositories;

public interface IReviewRepository : IRepository<Review>
{
    Task<IReadOnlyList<Review>> GetApprovedForProductAsync(int productId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, RatingSummary>> GetRatingSummariesAsync(IEnumerable<int> productIds, CancellationToken ct = default);
    Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken ct = default);
    Task<PagedResult<Review>> SearchAsync(int page, int pageSize, CancellationToken ct = default);
}
