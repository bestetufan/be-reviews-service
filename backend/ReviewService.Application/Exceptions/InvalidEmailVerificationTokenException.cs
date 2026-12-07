namespace ReviewService.Application.Exceptions;

/// <summary>
/// An expired, already used and unknown activation token all answer with this
/// one message, so the endpoint cannot be used to probe which tokens exist.
/// </summary>
public class InvalidEmailVerificationTokenException : Exception
{
    public const string DefaultMessage =
        "The email confirmation link is invalid or has expired.";

    /// <inheritdoc/>
    public InvalidEmailVerificationTokenException()
        : base(DefaultMessage)
    {
    }

    /// <inheritdoc/>
    public InvalidEmailVerificationTokenException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public InvalidEmailVerificationTokenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
