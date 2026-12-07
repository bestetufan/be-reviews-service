namespace ReviewService.Domain.Exceptions;

/// <summary>
/// Raised when the caller already owns a list with the requested name. One
/// user's names are unique among their own lists, not across the whole site.
/// </summary>
public class UserListExistsException : ConflictException
{
    /// <inheritdoc/>
    public UserListExistsException()
    {
    }

    /// <inheritdoc/>
    public UserListExistsException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public UserListExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
