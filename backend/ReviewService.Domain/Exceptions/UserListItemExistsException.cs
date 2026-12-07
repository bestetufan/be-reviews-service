namespace ReviewService.Domain.Exceptions;

/// <summary>
/// Raised when an item is added to a list that already holds it. The unique
/// index is the last word when two requests race past the handler check.
/// </summary>
public class UserListItemExistsException : ConflictException
{
    /// <inheritdoc/>
    public UserListItemExistsException()
    {
    }

    /// <inheritdoc/>
    public UserListItemExistsException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public UserListItemExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
