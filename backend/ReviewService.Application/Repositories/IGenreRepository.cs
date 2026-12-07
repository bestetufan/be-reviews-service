using ReviewService.Application.Models;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IGenreRepository
{
    Task<IReadOnlyCollection<GenreManagementViewModel>> GetAllForManagementAsync(CancellationToken ct);

    Task<Genre?> GetByIdAsync(long id, CancellationToken ct);

    Task<string> NormalizeNameAsync(string name, CancellationToken ct);

    Task<bool> AnyByNormalizedNameAsync(string normalizedName, long? excludeId, CancellationToken ct);

    Task<int> CountItemsAsync(long genreId, CancellationToken ct);

    Task<long> AddAsync(Genre genre, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task DeleteAsync(Genre genre, CancellationToken ct);
}
