using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class CreateItemHandlerTests
{
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithImageUrl_ShouldStoreTheTrimmedAddress()
    {
        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, null, CancellationToken.None))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(
                It.Is<Item>(x => x.ImageUrl == "https://example.com/poster.jpg"),
                CancellationToken.None))
            .ReturnsAsync(5);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(5, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder()
                .WithId(5)
                .WithName("Dune")
                .WithImageUrl("https://example.com/poster.jpg")
                .InCategory(1, "Movies")
                .Build());

        var sut = new CreateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        var result = await sut.HandleAsync(
            new ItemCreateModel
            {
                Name = "Dune",
                CategoryId = 1,
                ImageUrl = "  https://example.com/poster.jpg  "
            },
            CancellationToken.None);

        result.ImageUrl.Should().Be("https://example.com/poster.jpg");
    }

    [Fact]
    public async Task HandleAsync_WithBlankImageUrl_ShouldStoreNull()
    {
        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, null, CancellationToken.None))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(
                It.Is<Item>(x => x.ImageUrl == null),
                CancellationToken.None))
            .ReturnsAsync(5);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(5, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder()
                .WithId(5)
                .WithName("Dune")
                .InCategory(1, "Movies")
                .Build());

        var sut = new CreateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            new ItemCreateModel { Name = "Dune", CategoryId = 1, ImageUrl = "   " },
            CancellationToken.None);
    }

    [Fact]
    public async Task HandleAsync_WithGenres_ShouldAttachTheResolvedRowsInThePickedOrder()
    {
        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, null, CancellationToken.None))
            .ReturnsAsync(false);

        var sciFi = new Genre
        {
            Id = 11,
            Name = "Sci-Fi",
            NormalizedName = "sci-fi"
        };
        var drama = new Genre
        {
            Id = 12,
            Name = "Drama",
            NormalizedName = "drama"
        };

        _repositoryMock
            .Setup(r => r.GetOrCreateGenresAsync(
                It.Is<IReadOnlyCollection<string>>(names =>
                    names.SequenceEqual(new[] { "Sci-Fi", "Drama" })),
                CancellationToken.None))
            .ReturnsAsync(new[] { sciFi, drama });

        Item? created = null;

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Item>(), CancellationToken.None))
            .Callback<Item, CancellationToken>((item, _) => created = item)
            .ReturnsAsync(5);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(5, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder()
                .WithId(5)
                .WithName("Dune")
                .InCategory(1, "Movies")
                .WithGenres("Sci-Fi", "Drama")
                .Build());

        var sut = new CreateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        var result = await sut.HandleAsync(
            new ItemCreateModel
            {
                Name = "Dune",
                CategoryId = 1,
                Genres = ["Sci-Fi", "Drama"]
            },
            CancellationToken.None);

        created!.ItemGenres.Select(q => q.Genre!.Name)
            .Should().Equal("Sci-Fi", "Drama");
        created.ItemGenres.Select(q => q.Position).Should().Equal(0, 1);
        result.Genres.Should().Equal("Sci-Fi", "Drama");
    }

    [Fact]
    public async Task HandleAsync_WithoutGenres_ShouldNotResolveTheCatalogue()
    {
        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, null, CancellationToken.None))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Item>(), CancellationToken.None))
            .ReturnsAsync(5);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(5, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder()
                .WithId(5)
                .WithName("Dune")
                .InCategory(1, "Movies")
                .Build());

        var sut = new CreateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        var result = await sut.HandleAsync(
            new ItemCreateModel { Name = "Dune", CategoryId = 1 },
            CancellationToken.None);

        result.Genres.Should().BeEmpty();
        _repositoryMock.Verify(
            r => r.GetOrCreateGenresAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task HandleAsync_WhenStoredRowCannotBeReadBack_ShouldThrowEntityNotFoundException()
    {
        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, null, CancellationToken.None))
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Item>(), CancellationToken.None))
            .ReturnsAsync(5);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(5, CancellationToken.None))
            .ReturnsAsync((Item?)null);

        var sut = new CreateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(
            new ItemCreateModel { Name = "Dune", CategoryId = 1 },
            CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }
}
