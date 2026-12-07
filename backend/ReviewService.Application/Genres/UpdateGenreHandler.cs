using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Genres;

public class UpdateGenreHandler(IGenreRepository genreRepository)
{
    public async Task HandleAsync(long id, GenreNameModel model, CancellationToken ct)
    {
        Genre genre = await genreRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        var name = GenreNameRules.Normalize(model.Name);
        var normalizedName = await genreRepository.NormalizeNameAsync(name, ct);
        if (await genreRepository.AnyByNormalizedNameAsync(normalizedName, id, ct))
        {
            throw new GenreExistsException($"A genre named \"{name}\" already exists.");
        }

        genre.Name = name;
        genre.NormalizedName = normalizedName;
        await genreRepository.SaveChangesAsync(ct);
    }
}
