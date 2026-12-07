namespace ReviewService.Application.Models;

/// <summary>
/// The user a refresh token belongs to, plus the security stamp it was issued
/// with. The stamp lets the refresh endpoint reject a token whose account has
/// since reset its password or changed role.
/// </summary>
public sealed record RefreshTokenIdentity(long UserId, string SecurityStamp);
