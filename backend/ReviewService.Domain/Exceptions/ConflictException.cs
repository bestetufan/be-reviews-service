namespace ReviewService.Domain.Exceptions;

public abstract class ConflictException : Exception
{
    protected ConflictException()
    {
    }

    protected ConflictException(string message)
        : base(message)
    {
    }

    protected ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
