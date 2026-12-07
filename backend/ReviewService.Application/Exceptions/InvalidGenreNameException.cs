namespace ReviewService.Application.Exceptions;

public class InvalidGenreNameException : Exception
{
    public InvalidGenreNameException(string message)
        : base(message)
    {
    }
}
