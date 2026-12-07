using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Unit.Handlers;

public class GetGenresHandlerTests
{
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_ShouldExposeTheWholeCatalogueInRepositoryOrder()
    {
        _repositoryMock
            .Setup(r => r.GetAllGenresAsync(CancellationToken.None))
            .ReturnsAsync(new[]
            {
                new Genre { Id = 4, Name = "Adventure", NormalizedName = "adventure" },
                new Genre { Id = 9, Name = "Sci-Fi", NormalizedName = "sci-fi" }
            });

        var sut = new GetGenresHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync(CancellationToken.None);

        result.Should().HaveCount(2);
        result.Select(q => q.Name).Should().Equal("Adventure", "Sci-Fi");
        result.Select(q => q.Id).Should().Equal(4, 9);
    }
}
