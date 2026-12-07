namespace ReviewService.Application.Models;

/// <summary>
/// One entry of the genre catalogue. The administrator's item form searches
/// this list; the id is stable even if the display name later changes.
/// </summary>
public class GenreViewModel
{
    public long Id { get; init; }

    public required string Name { get; init; }
}
