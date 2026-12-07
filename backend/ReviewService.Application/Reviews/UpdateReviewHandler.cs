using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Reviews;

public class UpdateReviewHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IReviewRepository _reviewRepository;

    public UpdateReviewHandler(TimeProvider timeProvider, IReviewRepository reviewRepository)
    {
        _timeProvider = timeProvider;
        _reviewRepository = reviewRepository;
    }

    public async Task HandleAsync(long id, long userId, ReviewUpdateModel model, CancellationToken ct)
    {
        Review review = await _reviewRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        // A review owned by someone else is reported as missing, never as 403:
        // the response must not reveal that the row exists.
        if (review.UserId != userId)
        {
            throw new EntityNotFoundException($"No record found with id {id}");
        }

        // The loaded entity is tracked, so only the editable fields change.
        // Authorship, item binding and the creation timestamp stay put.
        review.Title = model.Title;
        review.ReviewText = model.Review;
        review.Rating = model.Rating;
        review.UpdatedAt = _timeProvider.GetUtcNow();

        await _reviewRepository.SaveChangesAsync(ct);
    }
}
