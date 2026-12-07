using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    /// <summary>
    /// The functional unique indexes created by the migration. A unique
    /// violation is translated by constraint name, so the client is told which
    /// field clashed instead of always hearing about the username.
    /// </summary>
    private const string UsernameIndexName = "IX_user_Username_Lower";

    private const string EmailIndexName = "IX_user_Email_Lower";

    private const string UsernameTakenMessage = "This username is already taken.";

    private const string EmailTakenMessage = "This email address is already in use.";

    private const int UsernameGenerationAttempts = 20;

    private readonly ReviewServiceDbContext _context;
    private readonly IPasswordService _passwordService;
    private readonly TimeProvider _timeProvider;

    public UserRepository(
        ReviewServiceDbContext context,
        IPasswordService passwordService,
        TimeProvider timeProvider)
    {
        _context = context;
        _passwordService = passwordService;
        _timeProvider = timeProvider;
    }

    public async Task<User> LoginAsync(string email, string password, CancellationToken ct)
    {
        var normalizedEmail = NormalizeEmail(email);

        // The address is stored trimmed and lower-cased, and the unique index is
        // on lower("Email"), so this comparison is both case-insensitive and
        // able to use the index.
        var user = await _context.Users
            .FirstOrDefaultAsync(q => q.DeletedAt == null && q.Email.ToLower() == normalizedEmail, ct);

        if (user == null)
        {
            // The same bcrypt work as a wrong password, so the response time does
            // not reveal whether the account exists.
            _passwordService.VerifyDummy(password);
            throw new InvalidUsernameOrPasswordException();
        }

        if (!_passwordService.Verify(password, user.PasswordHash))
            throw new InvalidUsernameOrPasswordException();

        return user;
    }

    public async Task<User> RegisterAsync(string email, string password, CancellationToken ct)
    {
        var normalizedEmail = NormalizeEmail(email);

        if (await EmailExistsAsync(normalizedEmail, ct))
            throw new UserExistsException(EmailTakenMessage);

        var baseUsername = UsernamePolicy.SuggestFromEmail(normalizedEmail);

        for (var attempt = 0; attempt < UsernameGenerationAttempts; attempt++)
        {
            var candidate = UsernamePolicy.WithSuffix(baseUsername, attempt);

            if (await UsernameExistsAsync(candidate, ct))
                continue;

            var newUser = CreateUser(candidate, password, normalizedEmail);
            await _context.Users.AddAsync(newUser, ct);

            try
            {
                await _context.SaveChangesAsync(ct);
                return newUser;
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // A concurrent registration took the candidate between the check
                // and the insert. The address conflict is final; a username
                // conflict just moves on to the next candidate.
                var postgres = (PostgresException)exception.InnerException!;
                _context.Entry(newUser).State = EntityState.Detached;

                if (postgres.ConstraintName == EmailIndexName)
                    throw new UserExistsException(EmailTakenMessage, exception);
            }
        }

        throw new UserExistsException(UsernameTakenMessage);
    }

    public async Task<User> RegisterWithUsernameAsync(
        string username,
        string password,
        string email,
        CancellationToken ct)
    {
        var normalizedUsername = username.Trim();
        var normalizedEmail = NormalizeEmail(email);

        if (await UsernameExistsAsync(normalizedUsername, ct))
            throw new UserExistsException(UsernameTakenMessage);

        if (await EmailExistsAsync(normalizedEmail, ct))
            throw new UserExistsException(EmailTakenMessage);

        var newUser = CreateUser(normalizedUsername, password, normalizedEmail);
        await _context.Users.AddAsync(newUser, ct);
        await SaveChangesAsync(ct);

        return newUser;
    }

    public async Task<UserPageResult> SearchPageAsync(
        string? search, int page, int pageSize, CancellationToken ct)
    {
        var safePage = Math.Max(page, 1);
        var safePageSize = Math.Max(pageSize, 1);
        var offset = ((long)safePage - 1) * safePageSize;

        if (string.IsNullOrWhiteSpace(search))
        {
            var query = _context.Users
                .AsNoTracking()
                .Where(q => q.DeletedAt == null);

            var totalCount = await query.CountAsync(ct);
            var users = await query
                .OrderBy(q => q.Username.ToLower())
                .ThenBy(q => q.Id)
                .Skip((int)offset)
                .Take(safePageSize)
                .ToListAsync(ct);

            return new UserPageResult { Users = users, TotalCount = totalCount };
        }

        var term = search.Trim();

        // The handle keeps the prefix and trigram branches of the public search,
        // so a typo still reaches the account and the same gin_trgm_ops index
        // serves the page. The contains branch adds the plain "anywhere in the
        // handle" match the admin screen promises. The address only needs ILIKE:
        // it is not indexed for trigram search and is normally typed in full.
        FormattableString countSql = $"""
            SELECT COUNT(*)::int AS "Value"
            FROM "user" AS u
            WHERE u."DeletedAt" IS NULL
              AND (
                  immutable_normalize(u."Username") LIKE '%' || immutable_normalize({term}) || '%'
                  OR immutable_normalize({term}) <% immutable_normalize(u."Username")
                  OR u."Email" ILIKE '%' || {term} || '%'
              )
            """;

        FormattableString pageSql = $"""
            SELECT u.*
            FROM "user" AS u
            WHERE u."DeletedAt" IS NULL
              AND (
                  immutable_normalize(u."Username") LIKE '%' || immutable_normalize({term}) || '%'
                  OR immutable_normalize({term}) <% immutable_normalize(u."Username")
                  OR u."Email" ILIKE '%' || {term} || '%'
              )
            ORDER BY lower(u."Username"), u."Id"
            LIMIT {safePageSize} OFFSET {offset}
            """;

        // The word-similarity threshold is transaction-local, so the count and
        // the page have to run inside the same transaction as the setting.
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await TrigramSearch.SetWordSimilarityThresholdAsync(_context, ct);

        var total = await _context.Database.SqlQuery<int>(countSql).SingleAsync(ct);
        var rows = await _context.Users.FromSql(pageSql).AsNoTracking().ToListAsync(ct);

        await transaction.CommitAsync(ct);

        return new UserPageResult { Users = rows, TotalCount = total };
    }

    public async Task<IReadOnlyCollection<User>> SearchByUsernameAsync(
        string search, int limit, CancellationToken ct)
    {
        var term = search.Trim();

        // The prefix branch is what makes typing "de" offer "demo"; the trigram
        // branch keeps a mistyped name reachable. The index in the migration is
        // on the same normalized expression, so both branches can use it.
        FormattableString sql = $"""
            SELECT u.*
            FROM "user" AS u
            WHERE u."DeletedAt" IS NULL
              AND (immutable_normalize(u."Username") LIKE immutable_normalize({term}) || '%'
                   OR immutable_normalize({term}) <% immutable_normalize(u."Username"))
            ORDER BY
                CASE
                    WHEN immutable_normalize(u."Username") = immutable_normalize({term})
                    THEN 0
                    ELSE 1
                END,
                word_similarity(
                    immutable_normalize({term}),
                    immutable_normalize(u."Username")) DESC,
                u."Username"
            LIMIT {limit}
            """;

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await TrigramSearch.SetWordSimilarityThresholdAsync(_context, ct);

        var users = await _context.Users.FromSql(sql).AsNoTracking().ToListAsync(ct);

        await transaction.CommitAsync(ct);

        return users;
    }

    public async Task<User> GetByIdAsync(long id, CancellationToken ct)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(q => q.Id == id && q.DeletedAt == null, ct);

        if (user is null)
            throw new EntityNotFoundException($"No record found with id {id}");

        return user;
    }

    public async Task<User?> FindByUsernameAsync(string username, CancellationToken ct)
    {
        var normalizedUsername = username.Trim().ToLowerInvariant();

        return await _context.Users
            .FirstOrDefaultAsync(
                q => q.DeletedAt == null && q.Username.ToLower() == normalizedUsername,
                ct);
    }

    public async Task<User?> FindByEmailAsync(string normalizedEmail, CancellationToken ct)
    {
        var email = NormalizeEmail(normalizedEmail);

        return await _context.Users
            .FirstOrDefaultAsync(q => q.DeletedAt == null && q.Email.ToLower() == email, ct);
    }

    public async Task<string?> GetSecurityStampAsync(long id, CancellationToken ct)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(q => q.Id == id)
            .Select(q => q.SecurityStamp)
            .FirstOrDefaultAsync(ct);
    }

    public async Task UpdateRoleAsync(long id, string role, CancellationToken ct)
    {
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(q => q.Id == id && q.DeletedAt == null, ct);

        if (existingUser is null)
            throw new EntityNotFoundException($"No record found with id {id}");

        // Only the role changes. Copying the field explicitly keeps the password
        // material and the username out of reach of this use case.
        var roleChanged = existingUser.Role != role;
        existingUser.Role = role;
        existingUser.UpdatedAt = _timeProvider.GetUtcNow();

        // A promotion or demotion must not wait for the old access token to
        // expire: rotating the stamp rejects the tokens issued under the old
        // role on their next request.
        if (roleChanged)
            existingUser.SecurityStamp = Guid.NewGuid().ToString("N");

        await SaveChangesAsync(ct);
    }

    public async Task<User> UpdateUsernameAsync(
        long id,
        string username,
        DateTimeOffset changedAt,
        CancellationToken ct)
    {
        var existingUser = await GetByIdAsync(id, ct);

        existingUser.Username = username.Trim();
        existingUser.UsernameChangedAt = changedAt;
        existingUser.UpdatedAt = changedAt;

        await SaveChangesAsync(ct);

        return existingUser;
    }

    public async Task<string?> DeleteAccountAsync(long id, DateTimeOffset deletedAt, CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        // A tombstoned account is already gone: the lookup treats it as missing.
        var user = await GetByIdAsync(id, ct);
        var imageUrl = user.ImageUrl;

        // The private workspace goes with the account. Reviews deliberately stay:
        // they reference the retained row, so the author only turns into the
        // "deleted user" label when the response is mapped.
        await _context.Watchlists
            .Where(q => q.UserId == id)
            .ExecuteDeleteAsync(ct);

        await _context.UserListItems
            .Where(item => _context.UserLists
                .Any(list => list.Id == item.UserListId && list.UserId == id))
            .ExecuteDeleteAsync(ct);

        await _context.UserLists
            .Where(q => q.UserId == id)
            .ExecuteDeleteAsync(ct);

        await _context.PasswordResetTokens
            .Where(q => q.UserId == id)
            .ExecuteDeleteAsync(ct);

        await _context.EmailVerificationTokens
            .Where(q => q.UserId == id)
            .ExecuteDeleteAsync(ct);

        // The row stays so the reviews keep their author. The reserved prefix and
        // the invalid domain make sure the old handle cannot be taken back and
        // the old address can never receive mail again.
        user.Email = $"deleted-{user.Id}@example.invalid";
        user.Username = $"deleted_{user.Id}";
        user.PasswordHash = string.Empty;
        user.ImageUrl = null;
        user.DeletedAt = deletedAt;
        // The stamp rotation makes the existing OnTokenValidated check reject an
        // access token that was issued before the deletion, instead of trusting
        // it until it expires an hour later.
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.UpdatedAt = deletedAt;

        await SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return imageUrl;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres)
        {
            // A concurrent registration or handle change passed the lookup
            // first; the unique index is the last word, and the client should
            // still see a 409 that names the field it clashed on.
            var message = postgres.ConstraintName == EmailIndexName
                ? EmailTakenMessage
                : UsernameTakenMessage;

            throw new UserExistsException(message, exception);
        }
    }

    private async Task<bool> UsernameExistsAsync(string username, CancellationToken ct)
    {
        var normalizedUsername = username.Trim().ToLowerInvariant();

        return await _context.Users
            .AnyAsync(q => q.Username.ToLower() == normalizedUsername, ct);
    }

    private async Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct)
    {
        return await _context.Users
            .AnyAsync(q => q.Email.ToLower() == normalizedEmail, ct);
    }

    private User CreateUser(string username, string password, string normalizedEmail) => new()
    {
        Username = username,
        PasswordHash = _passwordService.Hash(password),
        Email = normalizedEmail,
        // The activation link mailed right after this call is what confirms
        // the address; the sign-in refuses the account until then.
        IsEmailConfirmed = false,
        CreatedAt = _timeProvider.GetUtcNow()
    };

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
