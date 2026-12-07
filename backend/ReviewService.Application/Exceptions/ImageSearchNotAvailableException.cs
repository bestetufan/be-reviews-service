namespace ReviewService.Application.Exceptions;

/// <summary>
/// The category exists but no provider offers automatic image search for it
/// (books, games, POIs, or a category name nobody claimed). A client error, not
/// a server failure.
/// </summary>
public class ImageSearchNotAvailableException : Exception
{
    /// <inheritdoc/>
    public ImageSearchNotAvailableException()
    {
    }

    /// <inheritdoc/>
    public ImageSearchNotAvailableException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public ImageSearchNotAvailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
