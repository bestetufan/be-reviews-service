namespace ReviewService.Domain.Exceptions;

public class ForbiddenException : Exception
{
    /// <inheritdoc/>
    public ForbiddenException()
    {
    }

    /// <inheritdoc/>
    public ForbiddenException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public ForbiddenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
