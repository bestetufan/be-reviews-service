using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Items;

public class GetItemByIdHandler
{
    private readonly IItemRepository _itemRepository;
    private readonly IReviewRepository _reviewRepository;

    public GetItemByIdHandler(IItemRepository itemRepository, IReviewRepository reviewRepository)
    {
        _itemRepository = itemRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<ItemViewModel> HandleAsync(long id, CancellationToken ct)
    {
        Item item = await _itemRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        var viewModel = item.ToViewModel();

        IReadOnlyCollection<ItemRatingSummary> summaries =
            await _reviewRepository.GetRatingSummariesAsync(new[] { id }, ct);

        new[] { viewModel }.ApplyRatings(summaries);

        return viewModel;
    }
}
