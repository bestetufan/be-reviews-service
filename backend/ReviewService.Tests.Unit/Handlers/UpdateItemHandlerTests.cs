using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class UpdateItemHandlerTests
{
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithValidRequest_ShouldUpdateEditableFieldsAndSave()
    {
        var item = new ItemBuilder()
            .WithId(2)
            .WithName("Aliens")
            .WithDescription("old description")
            .WithImageUrl("https://old.example.com/a.jpg")
            .InCategory(1)
            .Build();

        var releaseDate = TestData.Timestamp.AddDays(3);
        var updatedAt = TestData.Timestamp.AddDays(1);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(item);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 4, 2, CancellationToken.None))
            .ReturnsAsync(false);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(updatedAt);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new UpdateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            2,
            new ItemUpdateModel
            {
                Name = "Dune",
                Description = "new description",
                ReleaseDate = releaseDate,
                ImageUrl = "https://new.example.com/b.jpg",
                CategoryId = 4
            },
            CancellationToken.None);

        item.Name.Should().Be("Dune");
        item.Description.Should().Be("new description");
        item.ReleaseDate.Should().Be(releaseDate);
        item.ImageUrl.Should().Be("https://new.example.com/b.jpg");
        item.CategoryId.Should().Be(4);
        item.UpdatedAt.Should().Be(updatedAt);
        item.Id.Should().Be(2);
        item.CreatedAt.Should().Be(TestData.Timestamp);
    }

    [Fact]
    public async Task HandleAsync_WithBlankImageUrl_ShouldClearTheStoredImage()
    {
        var item = new ItemBuilder()
            .WithId(2)
            .WithName("Aliens")
            .WithImageUrl("https://old.example.com/a.jpg")
            .InCategory(1)
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(item);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Aliens", 1, 2, CancellationToken.None))
            .ReturnsAsync(false);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new UpdateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            2,
            new ItemUpdateModel { Name = "Aliens", CategoryId = 1, ImageUrl = "   " },
            CancellationToken.None);

        item.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task HandleAsync_WithGenres_ShouldReplaceTheListAndKeepThePickedOrder()
    {
        var item = new ItemBuilder()
            .WithId(2)
            .WithName("Dune")
            .InCategory(1)
            .WithGenres("Sci-Fi", "Drama")
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(item);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, 2, CancellationToken.None))
            .ReturnsAsync(false);

        var drama = item.ItemGenres.Single(q => q.Genre!.Name == "Drama").Genre!;
        var adventure = new Genre
        {
            Id = 13,
            Name = "Adventure",
            NormalizedName = "adventure"
        };

        _repositoryMock
            .Setup(r => r.GetOrCreateGenresAsync(
                It.Is<IReadOnlyCollection<string>>(names =>
                    names.SequenceEqual(new[] { "Drama", "Adventure" })),
                CancellationToken.None))
            .ReturnsAsync(new[] { drama, adventure });

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new UpdateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            2,
            new ItemUpdateModel
            {
                Name = "Dune",
                CategoryId = 1,
                Genres = ["Drama", "Adventure"]
            },
            CancellationToken.None);

        item.ItemGenres.Select(q => q.Genre!.Name)
            .Should().Equal("Drama", "Adventure");
        item.ItemGenres.Select(q => q.Position).Should().Equal(0, 1);
        item.ItemGenres.Should().NotContain(q => q.Genre!.Name == "Sci-Fi");
    }

    [Fact]
    public async Task HandleAsync_WithoutGenres_ShouldClearTheListWithoutResolvingTheCatalogue()
    {
        var item = new ItemBuilder()
            .WithId(2)
            .WithName("Dune")
            .InCategory(1)
            .WithGenres("Sci-Fi")
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(item);

        _repositoryMock
            .Setup(r => r.AnyByNameAndCategoryAsync("Dune", 1, 2, CancellationToken.None))
            .ReturnsAsync(false);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new UpdateItemHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            2,
            new ItemUpdateModel { Name = "Dune", CategoryId = 1 },
            CancellationToken.None);

        item.ItemGenres.Should().BeEmpty();
        _repositoryMock.Verify(
            r => r.GetOrCreateGenresAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
