namespace ReviewService.Domain.Exceptions;

/// <summary>
/// A category cannot be removed while items still point at it. The RESTRICT
/// foreign key would reject the delete anyway; this exception turns that into a
/// message that names the reason instead of a database constraint.
/// </summary>
public class CategoryHasItemsException : ConflictException
{
    public const string DefaultMessage =
        "This category still has items. Move or delete them first.";

    /// <inheritdoc/>
    public CategoryHasItemsException()
        : base(DefaultMessage)
    {
    }

    /// <inheritdoc/>
    public CategoryHasItemsException(Exception innerException)
        : base(DefaultMessage, innerException)
    {
    }

    /// <inheritdoc/>
    public CategoryHasItemsException(string message)
        : base(message)
    {
    }

    /// <inheritdoc/>
    public CategoryHasItemsException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
