using ReviewService.Application.Models;

namespace ReviewService.Application.Images;

/// <summary>
/// An external catalogue that can answer with candidate posters for a title.
/// Implementations live in Infrastructure; the use case only sees this port, so
/// adding a catalogue such as IGDB later means one new implementation and one
/// registration.
/// </summary>
public interface IImageSearchProvider
{
    /// <summary>The catalogue's name, e.g. "TMDB".</summary>
    string SourceName { get; }

    /// <summary>
    /// The category names this provider can search, matched case-insensitively
    /// against the stored category name. A category missing from every provider
    /// has no automatic image search.
    /// </summary>
    IReadOnlyCollection<string> SupportedCategories { get; }

    /// <summary>
    /// At most <paramref name="limit"/> candidates, in the provider's own order.
    /// Throws <see cref="Exceptions.ImageSearchUnavailableException"/> when the
    /// provider cannot answer (missing key, timeout, refused request).
    /// </summary>
    Task<IReadOnlyCollection<ImageCandidate>> SearchAsync(
        string categoryName,
        string query,
        int limit,
        CancellationToken ct);
}
