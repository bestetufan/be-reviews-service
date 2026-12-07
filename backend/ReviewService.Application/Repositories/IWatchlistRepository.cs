using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IWatchlistRepository
{
    /// <summary>
    /// Returns the caller's entries with their item, so the read model can be
    /// mapped without a second query.
    /// </summary>
    Task<IReadOnlyCollection<Watchlist>> GetByUserIdAsync(long userId, CancellationToken ct);

    /// <summary>
    /// Returns the caller's entry for this item, or <c>null</c> when the caller
    /// has not watchlisted it. The "not found" decision belongs to the use case.
    /// </summary>
    Task<Watchlist?> GetByUserAndItemAsync(long userId, long itemId, CancellationToken ct);

    /// <summary>
    /// Answers whether the caller already has this item on their watchlist.
    /// </summary>
    Task<bool> AnyByUserAndItemAsync(long userId, long itemId, CancellationToken ct);

    Task AddAsync(Watchlist watchlist, CancellationToken ct);

    Task DeleteAsync(Watchlist watchlist, CancellationToken ct);
}
