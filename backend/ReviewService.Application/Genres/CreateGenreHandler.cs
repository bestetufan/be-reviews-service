using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Genres;

public class CreateGenreHandler(IGenreRepository genreRepository)
{
    public async Task<GenreManagementViewModel> HandleAsync(GenreNameModel model, CancellationToken ct)
    {
        var name = GenreNameRules.Normalize(model.Name);
        var normalizedName = await genreRepository.NormalizeNameAsync(name, ct);
        if (await genreRepository.AnyByNormalizedNameAsync(normalizedName, null, ct))
        {
            throw new GenreExistsException($"A genre named \"{name}\" already exists.");
        }

        var genre = new Genre { Name = name, NormalizedName = normalizedName };
        var id = await genreRepository.AddAsync(genre, ct);
        return new GenreManagementViewModel { Id = id, Name = name, ItemCount = 0 };
    }
}
