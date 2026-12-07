namespace ReviewService.Infrastructure.Options;

/// <summary>
/// TMDB credentials and endpoints. The key never reaches the repository: it is
/// read from user-secrets in development and from an environment variable
/// (<c>Tmdb__ApiKey</c>) everywhere else. A missing key must not stop the host —
/// only the image search answers <see cref="Application.Exceptions.ImageSearchUnavailableException"/>.
/// </summary>
public class TmdbOptions
{
    public const string SectionName = "Tmdb";

    /// <summary>The v3 API key, sent as the <c>api_key</c> query parameter.</summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// The v4 read access token, sent as a bearer token. When set it wins over
    /// <see cref="ApiKey"/>, so an installation can move to the newer credential
    /// without removing the old one first.
    /// </summary>
    public string? ReadAccessToken { get; set; }

    public string BaseUrl { get; set; } = "https://api.themoviedb.org/3/";

    /// <summary>
    /// The image base ends at the size segment, so a candidate is one complete
    /// URL in the width the poster panel needs (w500).
    /// </summary>
    public string ImageBaseUrl { get; set; } = "https://image.tmdb.org/t/p/w500";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ApiKey) || !string.IsNullOrWhiteSpace(ReadAccessToken);
}
