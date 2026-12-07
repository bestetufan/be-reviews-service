using FluentAssertions;
using Moq;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class SearchUsersHandlerTests
{
    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithEmptyTerm_ShouldNotAskTheRepository()
    {
        var sut = new SearchUsersHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync("   ", limit: 5, CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task HandleAsync_ShouldMapToThePublicProfileShape()
    {
        _repositoryMock
            .Setup(r => r.SearchByUsernameAsync("demo", 5, CancellationToken.None))
            .ReturnsAsync(
            [
                new UserBuilder()
                    .WithId(3)
                    .WithUsername("demo")
                    .WithEmail("demo@example.com")
                    .WithImageUrl("https://example.com/demo.jpg")
                    .Build()
            ]);

        var sut = new SearchUsersHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync("demo", limit: 0, CancellationToken.None);

        var user = result.Should().ContainSingle().Subject;
        user.Id.Should().Be(3);
        user.Username.Should().Be("demo");
        user.ImageUrl.Should().Be("https://example.com/demo.jpg");
    }

    [Fact]
    public async Task HandleAsync_WithOversizedLimit_ShouldClampTo20()
    {
        _repositoryMock
            .Setup(r => r.SearchByUsernameAsync("demo", SearchUsersHandler.MaxLimit, CancellationToken.None))
            .ReturnsAsync([]);

        var sut = new SearchUsersHandler(_repositoryMock.Object);

        await sut.HandleAsync("demo", limit: 500, CancellationToken.None);

        _repositoryMock.VerifyAll();
    }
}
