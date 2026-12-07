using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Unit.Builders;

/// <summary>
/// Builds a valid <see cref="Item"/>. <see cref="InCategory(long)"/> sets only
/// the foreign key, <see cref="InCategory(long, string)"/> also fills the
/// navigation property so mapping to a view model has a category name.
/// </summary>
internal sealed class ItemBuilder
{
    private long _id;
    private string _name = "some name";
    private string? _description = "some description";
    private DateTimeOffset? _releaseDate;
    private string? _imageUrl;
    private DateTimeOffset _createdAt = TestData.Timestamp;
    private DateTimeOffset? _updatedAt;
    private long _categoryId = 1;
    private string? _categoryName;
    private Category? _category;
    private string[] _genres = [];

    public ItemBuilder WithId(long id)
    {
        _id = id;
        return this;
    }

    public ItemBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public ItemBuilder WithDescription(string? description)
    {
        _description = description;
        return this;
    }

    public ItemBuilder WithReleaseDate(DateTimeOffset? releaseDate)
    {
        _releaseDate = releaseDate;
        return this;
    }

    public ItemBuilder WithImageUrl(string? imageUrl)
    {
        _imageUrl = imageUrl;
        return this;
    }

    public ItemBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public ItemBuilder WithUpdatedAt(DateTimeOffset? updatedAt)
    {
        _updatedAt = updatedAt;
        return this;
    }

    public ItemBuilder InCategory(long categoryId)
    {
        _categoryId = categoryId;
        _categoryName = null;
        _category = null;
        return this;
    }

    public ItemBuilder InCategory(long categoryId, string categoryName)
    {
        _categoryId = categoryId;
        _categoryName = categoryName;
        _category = null;
        return this;
    }

    public ItemBuilder InCategory(Category category)
    {
        _categoryId = category.Id;
        _categoryName = null;
        _category = category;
        return this;
    }

    /// <summary>
    /// Attaches genre rows in the given order, each with its own catalogue row.
    /// The position mirrors the order, which is what the item page reads.
    /// </summary>
    public ItemBuilder WithGenres(params string[] genres)
    {
        _genres = genres;
        return this;
    }

    public Item Build() => new()
    {
        Id = _id,
        Name = _name,
        Description = _description,
        ReleaseDate = _releaseDate,
        ImageUrl = _imageUrl,
        CreatedAt = _createdAt,
        UpdatedAt = _updatedAt,
        CategoryId = _categoryId,
        ItemGenres = _genres
            .Select((name, index) => new ItemGenre
            {
                ItemId = _id,
                Position = index,
                Genre = new Genre
                {
                    Id = index + 1,
                    Name = name,
                    NormalizedName = Genre.NormalizeName(name)
                }
            })
            .ToList(),
        Category = _category ?? (_categoryName is null
            ? null
            : new Category
            {
                Id = _categoryId,
                Name = _categoryName,
                CreatedAt = _createdAt
            })
    };
}
