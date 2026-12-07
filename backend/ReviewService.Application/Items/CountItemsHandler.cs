using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

public class CountItemsHandler
{
    private readonly IItemRepository _itemRepository;

    public CountItemsHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public Task<int> HandleAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        CancellationToken ct)
    {
        return _itemRepository.CountAsync(search, categoryId, genres, ct);
    }
}
