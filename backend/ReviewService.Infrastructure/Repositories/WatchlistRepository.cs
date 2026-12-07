using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// Persistence for the Watchlist aggregate. It stores and loads rows only; the
/// item-existence check, the duplicate rule and the idempotent delete live in
/// the use cases. The only domain exception thrown here translates a unique
/// constraint violation that slipped past a handler check because of a race.
/// </summary>
public class WatchlistRepository : IWatchlistRepository
{
    private readonly ReviewServiceDbContext _context;

    public WatchlistRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<Watchlist>> GetByUserIdAsync(long userId, CancellationToken ct)
    {
        var entries = await _context.Watchlists
            .Where(q => q.UserId == userId)
            .Include(q => q.Item)
            .ThenInclude(item => item!.Category)
            .ToListAsync(ct);

        return entries
            .OrderByDescending(q => q.CreatedAt)
            .ThenByDescending(q => q.Id)
            .ToArray();
    }

    public async Task<Watchlist?> GetByUserAndItemAsync(long userId, long itemId, CancellationToken ct)
    {
        return await _context.Watchlists
            .FirstOrDefaultAsync(q => q.UserId == userId && q.ItemId == itemId, ct);
    }

    public async Task<bool> AnyByUserAndItemAsync(long userId, long itemId, CancellationToken ct)
    {
        return await _context.Watchlists
            .AnyAsync(q => q.UserId == userId && q.ItemId == itemId, ct);
    }

    public async Task AddAsync(Watchlist watchlist, CancellationToken ct)
    {
        await _context.Watchlists.AddAsync(watchlist, ct);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent insert passed AnyByUserAndItemAsync first; the unique
            // index on (UserId, ItemId) is the last word, and the client should
            // still see a 409 instead of a 500.
            throw new ItemExistsException(
                $"Item with id {watchlist.ItemId} already exists on the watchlist",
                exception);
        }
    }

    public async Task DeleteAsync(Watchlist watchlist, CancellationToken ct)
    {
        // Both foreign keys of this row are CASCADE, so a delete cannot violate
        // one and there is no constraint to translate here.
        _context.Watchlists.Remove(watchlist);
        await _context.SaveChangesAsync(ct);
    }
}
