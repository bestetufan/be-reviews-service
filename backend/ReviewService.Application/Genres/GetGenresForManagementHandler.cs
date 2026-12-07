using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Genres;

public class GetGenresForManagementHandler(IGenreRepository genreRepository)
{
    public Task<IReadOnlyCollection<GenreManagementViewModel>> HandleAsync(CancellationToken ct) =>
        genreRepository.GetAllForManagementAsync(ct);
}
