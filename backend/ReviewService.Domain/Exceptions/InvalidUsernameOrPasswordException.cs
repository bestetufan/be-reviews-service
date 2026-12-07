namespace ReviewService.Domain.Exceptions;

/// <summary>
/// Credentials that do not match. The name is historical; sign-in is e-mail
/// only now, and the message is deliberately generic so an unknown address and
/// a wrong password cannot be told apart.
/// </summary>
public class InvalidUsernameOrPasswordException : Exception
{
    public const string DefaultMessage = "Invalid email or password.";

    public InvalidUsernameOrPasswordException()
        : base(DefaultMessage)
    {
    }

    public InvalidUsernameOrPasswordException(string message)
        : base(message)
    {
    }

    public InvalidUsernameOrPasswordException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
