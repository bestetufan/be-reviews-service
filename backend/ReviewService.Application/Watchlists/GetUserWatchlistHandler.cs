using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Watchlists;

public class GetUserWatchlistHandler
{
    private readonly IWatchlistRepository _watchlistRepository;
    private readonly IReviewRepository _reviewRepository;

    public GetUserWatchlistHandler(
        IWatchlistRepository watchlistRepository,
        IReviewRepository reviewRepository)
    {
        _watchlistRepository = watchlistRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<WatchlistViewModel>> HandleAsync(
        long userId,
        CancellationToken ct)
    {
        IReadOnlyCollection<Watchlist> watchlist =
            await _watchlistRepository.GetByUserIdAsync(userId, ct);

        IReadOnlyCollection<ItemRatingSummary> summaries =
            await _reviewRepository.GetRatingSummariesAsync(
                watchlist.Select(entry => entry.ItemId).Distinct().ToArray(),
                ct);

        var byItem = summaries.ToDictionary(summary => summary.ItemId);

        return watchlist
            .Select(entry => entry.ToViewModel(
                byItem.TryGetValue(entry.ItemId, out var summary) ? summary : null))
            .ToArray();
    }
}
