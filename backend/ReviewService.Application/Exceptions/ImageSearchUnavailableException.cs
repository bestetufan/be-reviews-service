namespace ReviewService.Application.Exceptions;

/// <summary>
/// A provider cannot answer right now: it is not configured, it timed out, or it
/// refused the request. The message is written for the administrator and must
/// stay free of keys, URLs and upstream response bodies; the real reason is
/// logged where it happens.
/// </summary>
public class ImageSearchUnavailableException : Exception
{
    public const string NotConfiguredMessage =
        "Image search is not configured on the server.";

    public const string ConfigurationErrorMessage =
        "Image search is not configured correctly on the server.";

    public const string ProviderFailedMessage =
        "The image provider is not available right now. Try again later.";

    /// <inheritdoc/>
    public ImageSearchUnavailableException()
    {
    }

    /// <inheritdoc/>
    public ImageSearchUnavailableException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public ImageSearchUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
