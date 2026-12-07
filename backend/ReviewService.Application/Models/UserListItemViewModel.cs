namespace ReviewService.Application.Models;

/// <summary>
/// One item inside a user-defined list. It carries the same display fields the
/// watchlist returns, so the list pages can reuse the poster and rating UI.
/// </summary>
public class UserListItemViewModel
{
    public long Id { get; init; }

    public long ItemId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public DateTimeOffset? ReleaseDate { get; init; }

    public string? ImageUrl { get; init; }

    public long CategoryId { get; init; }

    public required string CategoryName { get; init; }

    public double AverageRating { get; init; }

    public int ReviewCount { get; init; }
}
