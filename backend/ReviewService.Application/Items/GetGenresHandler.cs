using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

/// <summary>
/// The genre catalogue itself, not only the names currently attached to items.
/// The administrator's item form searches it, so a genre created for one item
/// can be picked for the next one without retyping it.
/// </summary>
public class GetGenresHandler
{
    private readonly IItemRepository _itemRepository;

    public GetGenresHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public async Task<IReadOnlyCollection<GenreViewModel>> HandleAsync(CancellationToken ct)
    {
        var genres = await _itemRepository.GetAllGenresAsync(ct);

        return genres
            .Select(genre => new GenreViewModel
            {
                Id = genre.Id,
                Name = genre.Name
            })
            .ToArray();
    }
}
