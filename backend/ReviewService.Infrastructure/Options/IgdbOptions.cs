namespace ReviewService.Infrastructure.Options;

/// <summary>
/// IGDB credentials and endpoints. The Twitch client id and secret are read from
/// configuration (<c>Igdb:ClientId</c> and <c>Igdb:ClientSecret</c>, or the
/// <c>Igdb__ClientId</c> and <c>Igdb__ClientSecret</c> environment variables).
/// A missing pair must not stop the host: only the game image search reports
/// "not configured".
/// </summary>
public class IgdbOptions
{
    public const string SectionName = "Igdb";

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    public string BaseUrl { get; set; } = "https://api.igdb.com/v4/";

    public string TokenBaseUrl { get; set; } = "https://id.twitch.tv/oauth2/";

    /// <summary>
    /// The cover size used for both the picker grid and the saved address.
    /// <c>cover_big_2x</c> is the retina variant of IGDB's 264x374 cover, so the
    /// stored image stays sharp when it is shown larger than a thumbnail.
    /// </summary>
    public string CoverSize { get; set; } = "t_cover_big_2x";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}
