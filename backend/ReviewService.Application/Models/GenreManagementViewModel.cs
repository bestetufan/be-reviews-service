namespace ReviewService.Application.Models;

/// <summary>Represents a genre and the number of items using it.</summary>
public sealed record GenreManagementViewModel
{
    public long Id { get; init; }

    public required string Name { get; init; }

    public int ItemCount { get; init; }
}
