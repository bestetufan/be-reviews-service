namespace ReviewService.Domain.Exceptions;

/// <summary>
/// The credentials were right, but the account has not confirmed its e-mail
/// address yet. The API answers 403 with this message so the client can offer
/// the activation link again instead of pretending the password was wrong.
/// </summary>
public class EmailNotConfirmedException : Exception
{
    public const string DefaultMessage =
        "Confirm your email address before signing in.";

    /// <inheritdoc/>
    public EmailNotConfirmedException()
        : base(DefaultMessage)
    {
    }

    /// <inheritdoc/>
    public EmailNotConfirmedException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public EmailNotConfirmedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
