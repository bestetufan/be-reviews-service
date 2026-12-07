namespace ReviewService.Application.Models;

/// <summary>
/// What <c>GET /admin/image-search</c> returns for one candidate.
/// </summary>
public class ImageCandidateViewModel
{
    public required string Title { get; init; }

    public int? Year { get; init; }

    public required string ImageUrl { get; init; }

    public required string SourceName { get; init; }

    public string? ExternalId { get; init; }
}
