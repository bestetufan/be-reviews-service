using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Reviews;

public class GetReviewByIdHandler
{
    private readonly IReviewRepository _reviewRepository;

    public GetReviewByIdHandler(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    public async Task<ReviewViewModel> HandleAsync(long id, CancellationToken ct)
    {
        Review review = await _reviewRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        return review.ToViewModel();
    }
}
