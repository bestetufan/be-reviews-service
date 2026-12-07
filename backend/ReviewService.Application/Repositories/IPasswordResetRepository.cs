using ReviewService.Application.Models;

namespace ReviewService.Application.Repositories;

/// <summary>
/// Persistence for password reset tokens. The single-use guarantee lives in the
/// conditional update inside <see cref="ResetPasswordAsync"/>: two concurrent
/// requests with the same token can never both change the password.
/// </summary>
public interface IPasswordResetRepository
{
    /// <summary>
    /// How many reset e-mails this address received since <paramref name="since"/>.
    /// Works for an unknown address too (it answers zero), so the caller can run
    /// the same query either way.
    /// </summary>
    Task<int> CountIssuedSinceAsync(string normalizedEmail, DateTimeOffset since, CancellationToken ct);

    /// <summary>
    /// Stores a new token and marks every unused token of the same user as used,
    /// so only the newest link works.
    /// </summary>
    Task CreateAsync(
        long userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTime expiresAt,
        CancellationToken ct);

    /// <summary>
    /// Consumes the token and stores the new password and security stamp in one
    /// transaction. Returns null when the token is unknown, expired or already
    /// used, without telling the caller which of the three it was.
    /// </summary>
    Task<PasswordResetCompleted?> ResetPasswordAsync(
        string tokenHash,
        string passwordHash,
        string securityStamp,
        DateTime now,
        CancellationToken ct);
}
