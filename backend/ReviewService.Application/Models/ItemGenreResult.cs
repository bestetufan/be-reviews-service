namespace ReviewService.Application.Models;

/// <summary>
/// One genre offered by the browse filter, with the number of items that carry
/// it in the selected category. The count lets the UI show the busiest genres
/// first instead of cutting the list at an arbitrary alphabetical point.
/// </summary>
public class ItemGenreResult
{
    public string Name { get; set; } = string.Empty;

    public int ItemCount { get; set; }
}
