namespace ReviewService.Application.Models;

/// <summary>
/// One candidate poster an external provider returns. Nothing here is stored:
/// the administrator picks one, and only its address reaches the item row.
/// </summary>
public class ImageCandidate
{
    public required string Title { get; init; }

    public int? Year { get; init; }

    /// <summary>
    /// A complete address in a size that fits the poster panel, not a path the
    /// provider would have to be asked about again.
    /// </summary>
    public required string ImageUrl { get; init; }

    /// <summary>
    /// The catalogue behind the candidate, shown in the picker and on the
    /// credits page.
    /// </summary>
    public required string SourceName { get; init; }

    /// <summary>
    /// The provider's own identifier, kept so a later feature can ask about the
    /// same record again without searching by title.
    /// </summary>
    public string? ExternalId { get; init; }
}
