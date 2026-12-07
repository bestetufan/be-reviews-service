using ReviewService.Application.Models;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IReviewRepository
{
    Task<IReadOnlyCollection<Review>> GetByUserIdAsync(long userId, CancellationToken ct);

    Task<IReadOnlyCollection<Review>> GetByItemIdAsync(long itemId, CancellationToken ct);

    /// <summary>
    /// Returns one aggregate row per item that has at least one review. Items
    /// without reviews are absent from the answer, so callers treat a missing
    /// id as "no reviews" instead of a zero they cannot tell apart.
    /// </summary>
    Task<IReadOnlyCollection<ItemRatingSummary>> GetRatingSummariesAsync(
        IReadOnlyCollection<long> itemIds, CancellationToken ct);

    /// <summary>
    /// Returns the stored review, or <c>null</c> when no row matches. The
    /// "not found" decision and the ownership scope belong to the use case,
    /// not to persistence.
    /// </summary>
    Task<Review?> GetByIdAsync(long id, CancellationToken ct);

    Task<long> AddAsync(Review review, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task DeleteAsync(Review review, CancellationToken ct);
}
