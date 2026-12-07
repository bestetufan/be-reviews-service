namespace ReviewService.Domain.Exceptions;

public class ItemExistsException : ConflictException
{
    /// <inheritdoc/>
    public ItemExistsException()
    {
    }

    /// <inheritdoc/>
    public ItemExistsException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public ItemExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}