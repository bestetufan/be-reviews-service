using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Reviews;

public class CreateReviewHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IReviewRepository _reviewRepository;

    public CreateReviewHandler(TimeProvider timeProvider, IReviewRepository reviewRepository)
    {
        _timeProvider = timeProvider;
        _reviewRepository = reviewRepository;
    }

    public async Task<ReviewViewModel> HandleAsync(long userId, ReviewCreateModel model, CancellationToken ct)
    {
        // Authorship comes from the authenticated caller, never from the request body.
        var newReview = new Review
        {
            Title = model.Title,
            ReviewText = model.Review,
            Rating = model.Rating,
            CreatedAt = _timeProvider.GetUtcNow(),
            UserId = userId,
            ItemId = model.ItemId
        };

        var reviewId = await _reviewRepository.AddAsync(newReview, ct);

        return new ReviewViewModel
        {
            Id = reviewId,
            Title = model.Title,
            Review = model.Review,
            Rating = model.Rating,
            CreatedAt = newReview.CreatedAt,
            UserId = newReview.UserId,
            ItemId = model.ItemId
        };
    }
}
