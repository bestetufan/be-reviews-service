namespace ReviewService.Application.Models;

/// <summary>
/// A user as the admin screen sees it. Password material never leaves the API.
/// </summary>
public class UserViewModel
{
    public long Id { get; init; }

    public required string Username { get; init; }

    public required string Email { get; init; }

    public required string Role { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
