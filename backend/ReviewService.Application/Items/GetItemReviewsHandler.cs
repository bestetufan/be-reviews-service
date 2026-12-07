using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

public class GetItemReviewsHandler
{
    private readonly IReviewRepository _reviewRepository;

    public GetItemReviewsHandler(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<ReviewViewModel>> HandleAsync(long itemId, CancellationToken ct)
    {
        IReadOnlyCollection<Review> reviews = await _reviewRepository.GetByItemIdAsync(itemId, ct);

        return reviews.Select(review => review.ToViewModel()).ToArray();
    }
}
