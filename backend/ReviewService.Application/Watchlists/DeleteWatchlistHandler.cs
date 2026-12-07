using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Watchlists;

public class DeleteWatchlistHandler
{
    private readonly IWatchlistRepository _watchlistRepository;

    public DeleteWatchlistHandler(IWatchlistRepository watchlistRepository)
    {
        _watchlistRepository = watchlistRepository;
    }

    public async Task HandleAsync(long userId, long itemId, CancellationToken ct)
    {
        Watchlist? watchlist = await _watchlistRepository.GetByUserAndItemAsync(userId, itemId, ct);

        // DELETE is idempotent: the caller's intent (the item is not on their
        // watchlist) already holds, whether the row is missing or belongs to
        // someone else. It answers 204 instead of revealing the row with 404/403.
        if (watchlist is null)
        {
            return;
        }

        await _watchlistRepository.DeleteAsync(watchlist, ct);
    }
}
