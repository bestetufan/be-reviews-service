namespace ReviewService.Domain.Exceptions;

public class GenreHasItemsException : ConflictException
{
    public const string DefaultMessage =
        "This genre still has items. Move or delete them first.";

    public GenreHasItemsException()
        : base(DefaultMessage)
    {
    }

    public GenreHasItemsException(Exception innerException)
        : base(DefaultMessage, innerException)
    {
    }

    public GenreHasItemsException(string message)
        : base(message)
    {
    }

    public GenreHasItemsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
