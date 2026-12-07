namespace ReviewService.Application.Models;

/// <summary>
/// The lean answer an agent tool needs from a search: enough to name the item
/// and decide whether to open it, and no ranking or category metadata.
/// </summary>
public class ItemSummaryViewModel
{
    public long Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }
}
