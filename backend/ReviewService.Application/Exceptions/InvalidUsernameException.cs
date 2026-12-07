namespace ReviewService.Application.Exceptions;

/// <summary>
/// A handle that fails the shape or forbidden-word rules. It is a bad request,
/// not a conflict: the value itself cannot be stored.
/// </summary>
public class InvalidUsernameException : Exception
{
    public InvalidUsernameException(string message)
        : base(message)
    {
    }
}
