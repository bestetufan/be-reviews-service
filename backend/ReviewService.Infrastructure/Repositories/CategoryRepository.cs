using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Repositories;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// Persistence for the Category aggregate. It stores and loads rows only; the
/// uniqueness check, the not-found decision and the "still has items" rule live
/// in the use cases. The only domain exceptions thrown here translate database
/// constraint violations that slipped past a handler check because of a race.
/// </summary>
public class CategoryRepository : ICategoryRepository
{
    private readonly ReviewServiceDbContext _context;

    public CategoryRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<Category>> GetAllAsync(CancellationToken ct)
    {
        return await _context.Categories.ToListAsync(ct);
    }

    public async Task<Category?> GetByIdAsync(long id, CancellationToken ct)
    {
        return await _context.Categories.FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<bool> AnyByNameAsync(string name, long? excludeId, CancellationToken ct)
    {
        var normalized = name.ToLower();

        var query = _context.Categories.Where(q => q.Name.ToLower() == normalized);

        if (excludeId is { } id)
        {
            query = query.Where(q => q.Id != id);
        }

        return await query.AnyAsync(ct);
    }

    public async Task<long> AddAsync(Category category, CancellationToken ct)
    {
        await _context.Categories.AddAsync(category, ct);
        await SaveChangesAsync(ct);

        return category.Id;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent insert passed AnyByNameAsync first; the unique index is
            // the last word, and the client should still see a 409 instead of a 500.
            throw new CategoryExistsException("Category with the same name already exists", exception);
        }
    }

    public async Task DeleteAsync(Category category, CancellationToken ct)
    {
        _context.Categories.Remove(category);

        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // An item was inserted after the handler checked for one; the RESTRICT
            // foreign key is the last word, and the client should still see a 409.
            throw new CategoryHasItemsException(exception);
        }
    }
}
