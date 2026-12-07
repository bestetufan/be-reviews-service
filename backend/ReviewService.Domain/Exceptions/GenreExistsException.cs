namespace ReviewService.Domain.Exceptions;

public class GenreExistsException : ConflictException
{
    public GenreExistsException(string message)
        : base(message)
    {
    }

    public GenreExistsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
