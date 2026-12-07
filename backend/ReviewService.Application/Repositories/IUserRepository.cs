using ReviewService.Application.Models;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IUserRepository
{
    /// <summary>
    /// Signs a user in with the e-mail address. An unknown address and a wrong
    /// password raise the same exception, so the two cases cannot be told apart.
    /// </summary>
    Task<User> LoginAsync(string email, string password, CancellationToken ct);

    /// <summary>
    /// Creates the account and returns the stored row, so the caller can issue
    /// the activation token against its id without a second lookup. The address
    /// starts unconfirmed and the handle is derived from the address.
    /// </summary>
    Task<User> RegisterAsync(string email, string password, CancellationToken ct);

    /// <summary>
    /// Creates an account with an explicit handle. Used by the demo seed and the
    /// configured administrator bootstrap, which need a predictable name; the
    /// public registration endpoint has no handle field.
    /// </summary>
    Task<User> RegisterWithUsernameAsync(
        string username, string password, string email, CancellationToken ct);

    /// <summary>
    /// One page of the accounts, ordered by the case-insensitive handle and the
    /// id so paging is stable. A non-empty <paramref name="search"/> matches the
    /// handle with the same prefix and trigram logic as
    /// <see cref="SearchByUsernameAsync"/>, and the address with a
    /// case-insensitive contains. A tombstoned account is never returned.
    /// </summary>
    Task<UserPageResult> SearchPageAsync(
        string? search, int page, int pageSize, CancellationToken ct);

    /// <summary>
    /// Usernames matching the term. A prefix match comes first, then trigram
    /// similarity, so a typo still reaches the account. The caller maps the
    /// rows to the public profile shape.
    /// </summary>
    Task<IReadOnlyCollection<User>> SearchByUsernameAsync(
        string search, int limit, CancellationToken ct);

    /// <summary>
    /// A tombstoned account (DeletedAt set) is treated as missing, so a profile
    /// or a refresh that outlived the deletion answers like an unknown id.
    /// </summary>
    Task<User> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// Returns null instead of throwing when the username is unknown: the caller
    /// is a startup check that only reports a missing configured administrator.
    /// A tombstoned account is never returned.
    /// </summary>
    Task<User?> FindByUsernameAsync(string username, CancellationToken ct);

    /// <summary>
    /// Looks a user up by the normalized e-mail address. Returns null when the
    /// address is unknown, because the password reset request must not tell the
    /// two cases apart. A tombstoned account is never returned, so deletion
    /// silences the reset and activation mail as well.
    /// </summary>
    Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken ct);

    /// <summary>
    /// Selects only the security stamp, so validating a token does not load the
    /// password hash or the profile.
    /// </summary>
    Task<string?> GetSecurityStampAsync(long id, CancellationToken ct);

    Task UpdateRoleAsync(long id, string role, CancellationToken ct);

    /// <summary>
    /// Stores a new handle and the instant it changed. The caller has already
    /// validated the shape, the forbidden words and the cooldown; the database's
    /// lower-case unique index decides the final race.
    /// </summary>
    Task<User> UpdateUsernameAsync(
        long id, string username, DateTimeOffset changedAt, CancellationToken ct);

    /// <summary>
    /// Stores the tombstone and removes the rows that belong to the account's
    /// private workspace, all in one transaction. Reviews are deliberately left
    /// alone: they keep pointing at the retained row.
    /// </summary>
    /// <returns>The profile image URL that was attached before the tombstone.</returns>
    Task<string?> DeleteAccountAsync(long id, DateTimeOffset deletedAt, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
