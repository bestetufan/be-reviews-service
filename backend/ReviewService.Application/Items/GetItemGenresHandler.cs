using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

/// <summary>
/// The genre names the filter offers, with how many items carry each one. A
/// category narrows the list, so the home page never shows a genre that no item
/// in the selected category carries.
/// </summary>
public class GetItemGenresHandler
{
    private readonly IItemRepository _itemRepository;

    public GetItemGenresHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public Task<IReadOnlyCollection<ItemGenreResult>> HandleAsync(
        long? categoryId, CancellationToken ct)
    {
        return _itemRepository.GetGenresAsync(categoryId, ct);
    }
}
