using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Reviews;

public class DeleteReviewHandler
{
    private readonly IReviewRepository _reviewRepository;

    public DeleteReviewHandler(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task HandleAsync(long id, long userId, CancellationToken ct)
    {
        Review? review = await _reviewRepository.GetByIdAsync(id, ct);

        // DELETE is idempotent: the caller's intent (no review of theirs is left
        // with this id) already holds, whether the row is missing or belongs to
        // someone else. It answers 204 instead of revealing the row with 404/403.
        if (review is null || review.UserId != userId)
        {
            return;
        }

        await _reviewRepository.DeleteAsync(review, ct);
    }
}
