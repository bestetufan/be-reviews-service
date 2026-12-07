namespace ReviewService.Domain.Exceptions;

public class UserExistsException : ConflictException
{
    /// <inheritdoc/>
    public UserExistsException()
    {
    }

    /// <inheritdoc/>
    public UserExistsException(string message) 
        : base(message)
    {
    }

    /// <inheritdoc/>
    public UserExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}