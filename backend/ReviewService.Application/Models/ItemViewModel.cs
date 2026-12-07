namespace ReviewService.Application.Models;

public class ItemViewModel
{
    public long Id { get; init; }
    
    public required string Name { get; set; }
    
    public string? Description { get; set; }
    
    public DateTimeOffset? ReleaseDate { get; set; }
    
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Genre names in the order the administrator picked them; empty when the
    /// item has none.
    /// </summary>
    public IReadOnlyList<string> Genres { get; init; } = [];
    
    public required long CategoryId { get; set; }
    
    public required string CategoryName { get; set; }

    /// <summary>
    /// Mean of every review's rating, or 0 when the item has none. Filled by
    /// the read handlers from the review aggregate, never stored on the item.
    /// </summary>
    public double AverageRating { get; set; }

    public int ReviewCount { get; set; }
}