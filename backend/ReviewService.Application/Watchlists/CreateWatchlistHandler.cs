using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Watchlists;

public class CreateWatchlistHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IItemRepository _itemRepository;
    private readonly IWatchlistRepository _watchlistRepository;

    public CreateWatchlistHandler(
        TimeProvider timeProvider,
        IItemRepository itemRepository,
        IWatchlistRepository watchlistRepository)
    {
        _timeProvider = timeProvider;
        _itemRepository = itemRepository;
        _watchlistRepository = watchlistRepository;
    }

    public async Task HandleAsync(long userId, long itemId, CancellationToken ct)
    {
        // The item has to exist before the entry can point at it; the database
        // foreign key is only the race-condition backstop behind this check.
        if (await _itemRepository.GetByIdAsync(itemId, ct) is null)
        {
            throw new EntityNotFoundException($"No item found with id {itemId}");
        }

        // One entry per user and item: the unique index enforces it, and this
        // check answers 409 before the insert instead of after a failed save.
        if (await _watchlistRepository.AnyByUserAndItemAsync(userId, itemId, ct))
        {
            throw new ItemExistsException($"Item with id {itemId} already exists on the watchlist");
        }

        var newWatchlist = new Watchlist
        {
            CreatedAt = _timeProvider.GetUtcNow(),
            UserId = userId,
            ItemId = itemId
        };

        await _watchlistRepository.AddAsync(newWatchlist, ct);
    }
}
