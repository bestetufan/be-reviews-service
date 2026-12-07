namespace ReviewService.Application.Models;

/// <summary>
/// The signed-in user's own account as the profile screen reads it. Password
/// material never leaves the API.
/// </summary>
public class UserProfileViewModel
{
    public long Id { get; init; }

    public required string Username { get; init; }

    public required string Email { get; init; }

    public required string Role { get; init; }

    public string? ImageUrl { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// When the handle last changed, or null if it never has. The preferences
    /// screen uses it to explain the 30-day cooldown before a submit.
    /// </summary>
    public DateTimeOffset? UsernameChangedAt { get; init; }
}
