using Microsoft.EntityFrameworkCore;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Infrastructure.Repositories;

public class EmailVerificationRepository : IEmailVerificationRepository
{
    private readonly ReviewServiceDbContext _context;

    public EmailVerificationRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<int> CountIssuedSinceAsync(
        string normalizedEmail,
        DateTimeOffset since,
        CancellationToken ct)
    {
        // SQLite (the unit-test provider) cannot compare DateTimeOffset values in
        // SQL, so the timestamps are selected and counted here. The list is one
        // row per activation mail and the hourly limit keeps it small.
        var timestamps = await _context.EmailVerificationTokens
            .Where(q => q.User!.Email == normalizedEmail)
            .Select(q => q.CreatedAt)
            .ToListAsync(ct);

        return timestamps.Count(createdAt => createdAt >= since);
    }

    public async Task CreateAsync(
        long userId,
        string tokenHash,
        DateTimeOffset createdAt,
        DateTime expiresAt,
        CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);

        // Only the newest link may work. Old rows stay for the hourly e-mail
        // budget, so they are marked used instead of deleted.
        await _context.EmailVerificationTokens
            .Where(q => q.UserId == userId && q.UsedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(q => q.UsedAt, createdAt),
                ct);

        await _context.EmailVerificationTokens.AddAsync(
            new EmailVerificationToken
            {
                UserId = userId,
                TokenHash = tokenHash,
                CreatedAt = createdAt,
                ExpiresAt = expiresAt
            },
            ct);

        await _context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<EmailVerificationCompleted?> ConfirmAsync(
        string tokenHash,
        DateTime now,
        CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        var nowOffset = new DateTimeOffset(now, TimeSpan.Zero);

        // The row is read only to learn which account it belongs to. Whether the
        // token may still be spent is decided by the update below.
        var token = await _context.EmailVerificationTokens
            .AsNoTracking()
            .Where(q => q.TokenHash == tokenHash)
            .Select(q => new { q.Id, q.UserId })
            .FirstOrDefaultAsync(ct);

        if (token is null)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        // One statement owns every condition: the hash, the single use and the
        // expiry. Two requests that read the same unused row race here, and
        // exactly one of them can set UsedAt.
        var consumed = await _context.EmailVerificationTokens
            .Where(q => q.TokenHash == tokenHash
                        && q.UsedAt == null
                        && q.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(q => q.UsedAt, nowOffset),
                ct);

        if (consumed != 1)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        var user = await _context.Users
            .AsNoTracking()
            .Where(q => q.Id == token.UserId)
            .Select(q => new { q.Email, q.Username })
            .FirstOrDefaultAsync(ct);

        if (user is null)
        {
            await transaction.RollbackAsync(ct);
            return null;
        }

        // The confirmation and the token consumption share one transaction, so
        // a crash can never leave a spent token without a confirmed address.
        await _context.Users
            .Where(q => q.Id == token.UserId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(q => q.IsEmailConfirmed, true)
                    .SetProperty(q => q.UpdatedAt, nowOffset),
                ct);

        // Every other outstanding link of this account dies with the click.
        await _context.EmailVerificationTokens
            .Where(q => q.UserId == token.UserId && q.Id != token.Id && q.UsedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(q => q.UsedAt, nowOffset),
                ct);

        await transaction.CommitAsync(ct);

        return new EmailVerificationCompleted(user.Email, user.Username);
    }
}
