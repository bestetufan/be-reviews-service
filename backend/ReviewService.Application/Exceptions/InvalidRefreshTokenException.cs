namespace ReviewService.Application.Exceptions;

public class InvalidRefreshTokenException : Exception
{
    public const string DefaultMessage = "The refresh token is invalid or has expired.";

    /// <inheritdoc/>
    public InvalidRefreshTokenException()
        : base(DefaultMessage)
    {
    }

    /// <inheritdoc/>
    public InvalidRefreshTokenException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public InvalidRefreshTokenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
