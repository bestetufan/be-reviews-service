namespace ReviewService.Domain.Exceptions;

public class CategoryExistsException : ConflictException
{
    /// <inheritdoc/>
    public CategoryExistsException()
    {
    }

    /// <inheritdoc/>
    public CategoryExistsException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public CategoryExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}