using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Services;

public interface IJwtTokenService
{
    public const string TokenTypeClaim = "token_type";
    public const string RoleClaim = "role";
    public const string SecurityStampClaim = "sstamp";
    public const string AccessTokenType = "access";
    public const string RefreshTokenType = "refresh";

    AuthTokens GenerateTokens(User user);

    /// <summary>
    /// Validates a refresh token and returns the user it belongs to, together
    /// with the security stamp it was issued with. The caller re-reads that user
    /// so the new tokens carry the current role and stamp instead of the ones
    /// captured when the refresh token was issued.
    /// </summary>
    RefreshTokenIdentity ReadRefreshTokenIdentity(string refreshToken);
}
