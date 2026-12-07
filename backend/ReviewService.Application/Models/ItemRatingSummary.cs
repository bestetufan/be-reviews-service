namespace ReviewService.Application.Models;

/// <summary>
/// One aggregate row per item: how many reviews it has and what they average.
/// The watchlist and the item read models share it, so the two surfaces cannot
/// disagree about a rating.
/// </summary>
public class ItemRatingSummary
{
    public long ItemId { get; init; }

    public double AverageRating { get; init; }

    public int ReviewCount { get; init; }
}
