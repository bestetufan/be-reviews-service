using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Items;

public class DeleteItemHandler
{
    private readonly IItemRepository _itemRepository;

    public DeleteItemHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public async Task HandleAsync(long id, CancellationToken ct)
    {
        Item? item = await _itemRepository.GetByIdAsync(id, ct);

        // DELETE is idempotent: the caller's intent (the row is gone) already
        // holds, so a missing item answers 204 instead of 404.
        if (item is null)
        {
            return;
        }

        await _itemRepository.DeleteAsync(item, ct);
    }
}
