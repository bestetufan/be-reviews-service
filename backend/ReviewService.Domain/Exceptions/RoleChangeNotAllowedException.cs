namespace ReviewService.Domain.Exceptions;

/// <summary>
/// A role change the API refuses: an unknown role, or a change that would leave
/// the caller without the administrator role it is using right now.
/// </summary>
public class RoleChangeNotAllowedException : Exception
{
    /// <inheritdoc/>
    public RoleChangeNotAllowedException()
    {
    }

    /// <inheritdoc/>
    public RoleChangeNotAllowedException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public RoleChangeNotAllowedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
