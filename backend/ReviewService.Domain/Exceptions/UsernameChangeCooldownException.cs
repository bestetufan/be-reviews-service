namespace ReviewService.Domain.Exceptions;

/// <summary>
/// The account already changed its handle inside the 30-day window. This is a
/// conflict with the stored history, not a permission problem.
/// </summary>
public class UsernameChangeCooldownException : ConflictException
{
    public UsernameChangeCooldownException(string message)
        : base(message)
    {
    }
}
