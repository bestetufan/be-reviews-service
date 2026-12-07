using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Unit.Builders;

/// <summary>
/// Builds a valid <see cref="Category"/>. Tests override only the fields they
/// care about; everything else keeps a deterministic default.
/// </summary>
internal sealed class CategoryBuilder
{
    private long _id;
    private string _name = "some name";
    private DateTimeOffset _createdAt = TestData.Timestamp;
    private DateTimeOffset? _updatedAt;

    public CategoryBuilder WithId(long id)
    {
        _id = id;
        return this;
    }

    public CategoryBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public CategoryBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public CategoryBuilder WithUpdatedAt(DateTimeOffset? updatedAt)
    {
        _updatedAt = updatedAt;
        return this;
    }

    public Category Build() => new()
    {
        Id = _id,
        Name = _name,
        CreatedAt = _createdAt,
        UpdatedAt = _updatedAt
    };
}
