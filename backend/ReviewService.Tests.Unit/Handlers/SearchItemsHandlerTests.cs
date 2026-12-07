using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class SearchItemsHandlerTests
{
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IReviewRepository> _reviewRepositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithPageIndexZero_ShouldAskForTheFirstPage()
    {
        _repositoryMock
            .Setup(r => r.SearchAsync(null, null, null, 1, 10, CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchItemsHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        await sut.HandleAsync(null, null, null, pageIndex: 0, pageSize: 10, CancellationToken.None);

        _repositoryMock.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_ShouldMapTheProjectionToTheListingShape()
    {
        _repositoryMock
            .Setup(r => r.SearchAsync("dune", null, null, 1, 10, CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemSearchResult
                {
                    Id = 7,
                    Name = "Dune",
                    Description = "A desert planet",
                    ReleaseDate = TestData.Timestamp,
                    CategoryId = 2,
                    CategoryName = "Movies",
                    Rank = 12.5
                }
            ]);

        _reviewRepositoryMock
            .Setup(r => r.GetRatingSummariesAsync(
                It.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 7 })),
                CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchItemsHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        var result = await sut.HandleAsync("dune", null, null, pageIndex: 1, pageSize: 10, CancellationToken.None);

        var item = result.Should().ContainSingle().Subject;
        item.Id.Should().Be(7);
        item.Name.Should().Be("Dune");
        item.Description.Should().Be("A desert planet");
        item.ReleaseDate.Should().Be(TestData.Timestamp);
        item.CategoryId.Should().Be(2);
        item.CategoryName.Should().Be("Movies");
    }

    [Fact]
    public async Task HandleAsync_WithRatings_ShouldApplyTheAggregateToTheListing()
    {
        _repositoryMock
            .Setup(r => r.SearchAsync("dune", null, null, 1, 10, CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemSearchResult
                {
                    Id = 7,
                    Name = "Dune",
                    CategoryId = 2,
                    CategoryName = "Movies"
                },
                new ItemSearchResult
                {
                    Id = 8,
                    Name = "Arrival",
                    CategoryId = 2,
                    CategoryName = "Movies"
                }
            ]);

        _reviewRepositoryMock
            .Setup(r => r.GetRatingSummariesAsync(
                It.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 7, 8 })),
                CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemRatingSummary
                {
                    ItemId = 7,
                    AverageRating = 4.5,
                    ReviewCount = 2
                }
            ]);

        var sut = new SearchItemsHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        var result = await sut.HandleAsync("dune", null, null, pageIndex: 1, pageSize: 10, CancellationToken.None);

        var rated = result.Should().ContainSingle(item => item.Id == 7).Subject;
        rated.AverageRating.Should().Be(4.5);
        rated.ReviewCount.Should().Be(2);

        var unrated = result.Should().ContainSingle(item => item.Id == 8).Subject;
        unrated.AverageRating.Should().Be(0);
        unrated.ReviewCount.Should().Be(0);
    }

    [Fact]
    public async Task HandleSummariesAsync_ShouldReturnOnlyIdNameAndDescription()
    {
        _repositoryMock
            .Setup(r => r.SearchAsync("dune", null, null, 1, SearchItemsHandler.DefaultSummaryLimit, CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemSearchResult
                {
                    Id = 7,
                    Name = "Dune",
                    Description = "A desert planet",
                    ReleaseDate = TestData.Timestamp,
                    CategoryId = 2,
                    CategoryName = "Movies",
                    Rank = 12.5
                }
            ]);

        var sut = new SearchItemsHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        var result = await sut.HandleSummariesAsync(
            "dune",
            categoryId: null,
            genre: null,
            limit: 0,
            CancellationToken.None);

        result.Should().BeEquivalentTo(new[]
        {
            new ItemSummaryViewModel
            {
                Id = 7,
                Name = "Dune",
                Description = "A desert planet"
            }
        });
    }

    [Fact]
    public async Task HandleSummariesAsync_WithOversizedLimit_ShouldClampTo20()
    {
        _repositoryMock
            .Setup(r => r.SearchAsync("dune", null, null, 1, SearchItemsHandler.MaxSummaryLimit, CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchItemsHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        await sut.HandleSummariesAsync("dune", null, genre: null, limit: 100, CancellationToken.None);

        _repositoryMock.VerifyAll();
    }
}
