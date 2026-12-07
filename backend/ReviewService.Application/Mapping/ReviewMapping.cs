using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class ReviewMapping
{
    /// <summary>
    /// The public label a review shows once its author deleted the account. The
    /// row is kept, but the handle must not leak and the profile is gone.
    /// </summary>
    public const string DeletedUserLabel = "Deleted user";

    public static ReviewViewModel ToViewModel(this Review review) => new()
    {
        Id = review.Id,
        Title = review.Title,
        Review = review.ReviewText,
        Rating = review.Rating,
        CreatedAt = review.CreatedAt,
        UserId = review.UserId,
        Username = review.User is { DeletedAt: not null }
            ? DeletedUserLabel
            : review.User?.Username,
        UserImageUrl = review.User is { DeletedAt: not null } ? null : review.User?.ImageUrl,
        IsDeleted = review.User is { DeletedAt: not null },
        ItemId = review.ItemId
    };
}
