using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface ICategoryRepository
{
    Task<IReadOnlyCollection<Category>> GetAllAsync(CancellationToken ct);

    /// <summary>
    /// Returns the stored category, or <c>null</c> when no row matches. The
    /// "not found" decision belongs to the use case, not to persistence.
    /// </summary>
    Task<Category?> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// Answers whether a category with this name already exists, ignoring case.
    /// <paramref name="excludeId"/> skips one row so a category can keep its own name.
    /// </summary>
    Task<bool> AnyByNameAsync(string name, long? excludeId, CancellationToken ct);

    Task<long> AddAsync(Category category, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task DeleteAsync(Category category, CancellationToken ct);
}
