using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Unit.Builders;

/// <summary>
/// Builds a valid <see cref="Review"/>. Use <see cref="ForUser"/> and
/// <see cref="OnItem"/> to express ownership without spelling out the other
/// columns.
/// </summary>
internal sealed class ReviewBuilder
{
    private long _id;
    private string _title = "some title";
    private string? _reviewText = "some review";
    private byte _rating = 5;
    private DateTimeOffset _createdAt = TestData.Timestamp;
    private DateTimeOffset? _updatedAt;
    private long _userId = 1;
    private long _itemId = 1;

    public ReviewBuilder WithId(long id)
    {
        _id = id;
        return this;
    }

    public ReviewBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public ReviewBuilder WithReview(string? reviewText)
    {
        _reviewText = reviewText;
        return this;
    }

    public ReviewBuilder WithRating(byte rating)
    {
        _rating = rating;
        return this;
    }

    public ReviewBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public ReviewBuilder WithUpdatedAt(DateTimeOffset? updatedAt)
    {
        _updatedAt = updatedAt;
        return this;
    }

    public ReviewBuilder ForUser(long userId)
    {
        _userId = userId;
        return this;
    }

    public ReviewBuilder OnItem(long itemId)
    {
        _itemId = itemId;
        return this;
    }

    public Review Build() => new()
    {
        Id = _id,
        Title = _title,
        ReviewText = _reviewText,
        Rating = _rating,
        CreatedAt = _createdAt,
        UpdatedAt = _updatedAt,
        UserId = _userId,
        ItemId = _itemId
    };
}
