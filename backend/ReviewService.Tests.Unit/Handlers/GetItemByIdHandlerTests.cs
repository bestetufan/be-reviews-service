using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class GetItemByIdHandlerTests
{
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IReviewRepository> _reviewRepositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithReviews_ShouldExposeTheAverageRating()
    {
        var item = new ItemBuilder()
            .WithId(1)
            .WithName("Dune")
            .InCategory(2, "Movies")
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(item);

        _reviewRepositoryMock
            .Setup(r => r.GetRatingSummariesAsync(
                It.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 1 })),
                CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemRatingSummary
                {
                    ItemId = 1,
                    AverageRating = 3.75,
                    ReviewCount = 4
                }
            ]);

        var sut = new GetItemByIdHandler(_repositoryMock.Object, _reviewRepositoryMock.Object);

        var result = await sut.HandleAsync(1, CancellationToken.None);

        result.AverageRating.Should().Be(3.75);
        result.ReviewCount.Should().Be(4);
    }

}
