namespace ReviewService.Domain.Models;

/// <summary>
/// The two roles the API knows. Everyone starts as a regular user; only an
/// administrator may change the catalogue or somebody else's role.
/// </summary>
public static class UserRole
{
    public const string User = "User";
    public const string Admin = "Admin";

    public static bool IsValid(string? role) => role is User or Admin;
}
