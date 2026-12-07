namespace ReviewService.Domain.Exceptions;

/// <summary>
/// A deletion the API refuses: an administrator cannot remove the account it is
/// signed in with, otherwise the last administrator could lock the admin screen
/// for everyone.
/// </summary>
public class AccountDeletionNotAllowedException : ConflictException
{
    /// <inheritdoc/>
    public AccountDeletionNotAllowedException()
    {
    }

    /// <inheritdoc/>
    public AccountDeletionNotAllowedException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public AccountDeletionNotAllowedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
