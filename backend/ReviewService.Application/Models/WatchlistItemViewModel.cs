namespace ReviewService.Application.Models;

public class WatchlistItemViewModel
{
    public required string Name { get; set; }
    
    public string? Description { get; set; }
    
    public DateTimeOffset? ReleaseDate { get; set; }

    public string? ImageUrl { get; set; }

    public long CategoryId { get; set; }

    public required string CategoryName { get; set; }

    /// <summary>
    /// Mean of every review's rating, or 0 when the item has none. It lets the
    /// watchlist sort by rating without a second request.
    /// </summary>
    public double AverageRating { get; set; }

    public int ReviewCount { get; set; }
}