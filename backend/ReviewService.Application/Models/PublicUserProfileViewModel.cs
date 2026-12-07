namespace ReviewService.Application.Models;

/// <summary>
/// Another account as its public profile reads it. The e-mail address is
/// deliberately absent: only the owner ever sees it, through <c>/users/me</c>.
/// </summary>
public class PublicUserProfileViewModel
{
    public long Id { get; init; }

    public required string Username { get; init; }

    public string? ImageUrl { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
