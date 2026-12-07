namespace ReviewService.Infrastructure.Options;

/// <summary>
/// Hardcover credentials and endpoint. The API token is read from configuration
/// (<c>Hardcover:ApiToken</c> or the <c>Hardcover__ApiToken</c> environment
/// variable) and is optional: a missing token must not stop the host, only the
/// Books image search reports "not configured".
///
/// The token is expected to carry only the <c>read:catalog</c> permission, so
/// the provider searches the catalogue and reads editions; it never asks for a
/// user library or profile. The token lifetime is chosen in the Hardcover
/// account settings and is not hard-coded here.
/// </summary>
public class HardcoverOptions
{
    public const string SectionName = "Hardcover";

    public string? ApiToken { get; set; }

    public string BaseUrl { get; set; } = "https://api.hardcover.app/v1/graphql";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiToken);
}
