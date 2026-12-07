namespace ReviewService.Application.Exceptions;

/// <summary>
/// An expired, already used and unknown reset token all answer with this one
/// message, so the endpoint cannot be used to probe which tokens exist.
/// </summary>
public class InvalidPasswordResetTokenException : Exception
{
    public const string DefaultMessage = "The password reset link is invalid or has expired.";

    /// <inheritdoc/>
    public InvalidPasswordResetTokenException()
        : base(DefaultMessage)
    {
    }

    /// <inheritdoc/>
    public InvalidPasswordResetTokenException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public InvalidPasswordResetTokenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
