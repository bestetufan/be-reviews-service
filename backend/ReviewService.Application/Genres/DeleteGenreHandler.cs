using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Genres;

public class DeleteGenreHandler(
    IGenreRepository genreRepository,
    IItemRepository itemRepository)
{
    public async Task HandleAsync(long id, CancellationToken ct)
    {
        Genre? genre = await genreRepository.GetByIdAsync(id, ct);
        if (genre is null)
        {
            return;
        }

        if (await itemRepository.AnyByGenreIdAsync(id, ct))
        {
            throw new GenreHasItemsException();
        }

        await genreRepository.DeleteAsync(genre, ct);
    }
}
