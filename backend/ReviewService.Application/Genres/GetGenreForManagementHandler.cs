using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Genres;

public class GetGenreForManagementHandler(IGenreRepository genreRepository)
{
    public async Task<GenreManagementViewModel> HandleAsync(long id, CancellationToken ct)
    {
        Genre genre = await genreRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        var itemCount = await genreRepository.CountItemsAsync(id, ct);
        return new GenreManagementViewModel
        {
            Id = genre.Id,
            Name = genre.Name,
            ItemCount = itemCount
        };
    }
}
