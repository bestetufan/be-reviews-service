using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class ImageCandidateMapping
{
    public static ImageCandidateViewModel ToViewModel(this ImageCandidate candidate) => new()
    {
        Title = candidate.Title,
        Year = candidate.Year,
        ImageUrl = candidate.ImageUrl,
        SourceName = candidate.SourceName,
        ExternalId = candidate.ExternalId
    };
}
