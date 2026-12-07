using ReviewService.Application.Models;

namespace ReviewService.Application.Repositories;

/// <summary>
/// Persistence for e-mail activation tokens. The single-use guarantee lives in
/// the conditional update inside <see cref="ConfirmAsync"/>: two concurrent
/// requests with the same token can never both confirm the account.
/// </summary>
public interface IEmailVerificationRepository
{
    /// <summary>
    /// How many activation e-mails this address received since
    /// <paramref name="since"/>. Works for an unknown address too (it answers
    /// zero), so the caller can run the same query either way.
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
    /// Consumes the token and marks the account's address as confirmed in one
    /// transaction. Returns null when the token is unknown, expired or already
    /// used, without telling the caller which of the three it was.
    /// </summary>
    Task<EmailVerificationCompleted?> ConfirmAsync(
        string tokenHash,
        DateTime now,
        CancellationToken ct);
}
