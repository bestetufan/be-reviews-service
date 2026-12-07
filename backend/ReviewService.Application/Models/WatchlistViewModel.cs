namespace ReviewService.Application.Models;

public class WatchlistViewModel
{
    public long Id { get; init; }
    
    public required long UserId { get; set; }
    
    public required long ItemId { get; set; }

    /// <summary>When the item was added to the watchlist; the default order.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    public WatchlistItemViewModel? Item { get; set; }
}