using FluentAssertions;
using Moq;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Tests.Unit.Handlers;

public class SearchItemOptionsHandlerTests
{
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("d")]
    public async Task HandleAsync_WithTermShorterThanTwoCharacters_ShouldNotAskTheRepository(
        string? q)
    {
        var sut = new SearchItemOptionsHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync(q, limit: SearchItemOptionsHandler.DefaultLimit, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_ShouldTrimTheTermAndUseTheDefaultLimit()
    {
        _repositoryMock
            .Setup(r => r.SearchOptionsAsync("du", SearchItemOptionsHandler.DefaultLimit, CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchItemOptionsHandler(_repositoryMock.Object);

        await sut.HandleAsync("  du  ", limit: 0, CancellationToken.None);

        _repositoryMock.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_WithOversizedLimit_ShouldClampTo50()
    {
        _repositoryMock
            .Setup(r => r.SearchOptionsAsync("du", SearchItemOptionsHandler.MaxLimit, CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchItemOptionsHandler(_repositoryMock.Object);

        await sut.HandleAsync("du", limit: 500, CancellationToken.None);

        _repositoryMock.VerifyAll();
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnOnlyTheIdAndTheLabel()
    {
        _repositoryMock
            .Setup(r => r.SearchOptionsAsync("dune", 20, CancellationToken.None))
            .ReturnsAsync(
            [
                new ItemOptionResult
                {
                    Id = 7,
                    Name = "Dune",
                    CategoryName = "Movies"
                }
            ]);

        var sut = new SearchItemOptionsHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync("dune", limit: 20, CancellationToken.None);

        var option = result.Should().ContainSingle().Subject;
        option.Id.Should().Be(7);
        option.Name.Should().Be("Dune");
        option.CategoryName.Should().Be("Movies");
    }
}
