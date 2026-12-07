using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// Persistence for user-defined lists and their entries. It stores and loads
/// rows only; the item-existence check, the ownership scope and the duplicate
/// rule live in the use cases. The unique indexes are the last word when two
/// requests race past a handler check, and their violations are translated so
/// the client still sees a 409 instead of a 500.
/// </summary>
public class UserListRepository : IUserListRepository
{
    private readonly ReviewServiceDbContext _context;

    public UserListRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<UserList>> GetByUserIdAsync(long userId, CancellationToken ct)
    {
        var lists = await _context.UserLists
            .Where(q => q.UserId == userId)
            .Include(q => q.User)
            .Include(q => q.Items)
                .ThenInclude(item => item.Item)
                    .ThenInclude(item => item!.Category)
            .ToListAsync(ct);

        return lists
            .OrderByDescending(q => q.CreatedAt)
            .ThenByDescending(q => q.Id)
            .ToArray();
    }

    public async Task<UserList?> GetByIdAsync(long id, CancellationToken ct)
    {
        return await _context.UserLists
            .Include(q => q.Items)
                .ThenInclude(item => item.Item)
                    .ThenInclude(item => item!.Category)
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<bool> AnyByNameAsync(
        long userId, string name, long? excludeId, CancellationToken ct)
    {
        return await _context.UserLists
            .AnyAsync(
                q => q.UserId == userId
                     && q.Name == name
                     && (excludeId == null || q.Id != excludeId),
                ct);
    }

    public async Task<UserListItem?> GetItemAsync(long listId, long itemId, CancellationToken ct)
    {
        return await _context.UserListItems
            .FirstOrDefaultAsync(q => q.UserListId == listId && q.ItemId == itemId, ct);
    }

    public async Task<long> AddAsync(UserList list, CancellationToken ct)
    {
        await _context.UserLists.AddAsync(list, ct);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new UserListExistsException(
                "You already have a list with that name",
                exception);
        }

        return list.Id;
    }

    public async Task AddItemAsync(UserListItem item, CancellationToken ct)
    {
        await _context.UserListItems.AddAsync(item, ct);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new UserListItemExistsException(
                "That item is already on the list",
                exception);
        }
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(UserList list, CancellationToken ct)
    {
        // The list-item foreign key is CASCADE, so the entries go with the list
        // and there is no constraint to translate here.
        _context.UserLists.Remove(list);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteItemAsync(UserListItem item, CancellationToken ct)
    {
        _context.UserListItems.Remove(item);
        await _context.SaveChangesAsync(ct);
    }
}
