using FluentAssertions;
using Moq;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class GetUsersHandlerTests
{
    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithNoPageSize_ShouldUseTheDefault()
    {
        var users = new[]
        {
            new UserBuilder().WithId(1).WithUsername("alice").Build()
        };

        _repositoryMock
            .Setup(r => r.SearchPageAsync("ali", 1, GetUsersHandler.DefaultPageSize, CancellationToken.None))
            .ReturnsAsync(new UserPageResult { Users = users, TotalCount = 1 });

        var sut = new GetUsersHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync("ali", 0, 0, CancellationToken.None);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(GetUsersHandler.DefaultPageSize);
        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle().Which.Username.Should().Be("alice");
    }

    [Fact]
    public async Task HandleAsync_WithAnOversizedPageSize_ShouldClampToTheMaximum()
    {
        _repositoryMock
            .Setup(r => r.SearchPageAsync(null, 1, GetUsersHandler.MaxPageSize, CancellationToken.None))
            .ReturnsAsync(new UserPageResult { Users = [], TotalCount = 0 });

        var sut = new GetUsersHandler(_repositoryMock.Object);

        var result = await sut.HandleAsync(null, 1, 500, CancellationToken.None);

        result.PageSize.Should().Be(GetUsersHandler.MaxPageSize);
    }
}
