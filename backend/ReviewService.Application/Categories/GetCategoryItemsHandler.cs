using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Categories;

public class GetCategoryItemsHandler
{
    private readonly IItemRepository _itemRepository;
    private readonly IReviewRepository _reviewRepository;

    public GetCategoryItemsHandler(IItemRepository itemRepository, IReviewRepository reviewRepository)
    {
        _itemRepository = itemRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<ItemViewModel>> HandleAsync(long categoryId, CancellationToken ct)
    {
        IReadOnlyCollection<Item> items = await _itemRepository.GetByCategoryIdAsync(categoryId, ct);
        var viewModels = items.Select(item => item.ToViewModel()).ToArray();

        if (viewModels.Length > 0)
        {
            IReadOnlyCollection<ItemRatingSummary> summaries =
                await _reviewRepository.GetRatingSummariesAsync(
                    viewModels.Select(item => item.Id).ToArray(),
                    ct);

            viewModels.ApplyRatings(summaries);
        }

        return viewModels;
    }
}
