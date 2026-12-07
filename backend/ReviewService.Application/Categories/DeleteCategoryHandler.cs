using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Categories;

public class DeleteCategoryHandler
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IItemRepository _itemRepository;

    public DeleteCategoryHandler(ICategoryRepository categoryRepository, IItemRepository itemRepository)
    {
        _categoryRepository = categoryRepository;
        _itemRepository = itemRepository;
    }

    public async Task HandleAsync(long id, CancellationToken ct)
    {
        Category? category = await _categoryRepository.GetByIdAsync(id, ct);

        // A missed delete is idempotent: the caller's intent (the row is gone)
        // already holds, so it answers 204 instead of a 404.
        if (category is null)
        {
            return;
        }

        // Only the yes/no matters here: the message names the reason, not how
        // many rows are in the way, so a count would be work for nothing.
        if (await _itemRepository.AnyByCategoryIdAsync(id, ct))
        {
            throw new CategoryHasItemsException();
        }

        await _categoryRepository.DeleteAsync(category, ct);
    }
}
