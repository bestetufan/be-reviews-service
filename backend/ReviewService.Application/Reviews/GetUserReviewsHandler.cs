using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Reviews;

public class GetUserReviewsHandler
{
    private readonly IReviewRepository _reviewRepository;

    public GetUserReviewsHandler(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<ReviewViewModel>> HandleAsync(long userId, CancellationToken ct)
    {
        IReadOnlyCollection<Review> reviews = await _reviewRepository.GetByUserIdAsync(userId, ct);

        return reviews.Select(review => review.ToViewModel()).ToArray();
    }
}
