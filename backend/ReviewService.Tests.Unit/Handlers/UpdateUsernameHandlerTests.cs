using FluentAssertions;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class UpdateUsernameHandlerTests
{
    private static readonly DateTimeOffset Now = TestData.Timestamp;

    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    public UpdateUsernameHandlerTests()
    {
        _timeProviderMock.Setup(r => r.GetUtcNow()).Returns(Now);
    }

    [Fact]
    public async Task HandleAsync_WithAnAllowedHandle_ShouldPersistItAndStartTheCooldown()
    {
        var user = new UserBuilder().WithId(1).WithUsername("old_name").Build();
        var updated = new UserBuilder().WithId(1).WithUsername("new_name").Build();

        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None)).ReturnsAsync(user);
        _repositoryMock
            .Setup(r => r.UpdateUsernameAsync(1, "new_name", Now, CancellationToken.None))
            .ReturnsAsync(updated);

        var result = await CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = "  new_name  " },
            CancellationToken.None);

        result.Username.Should().Be("new_name");
    }

    [Fact]
    public async Task HandleAsync_WhenTheAccountNeverChangedItsHandle_ShouldAllowTheFirstChange()
    {
        var user = new UserBuilder().WithId(1).WithUsername("old_name").Build();
        var updated = new UserBuilder().WithId(1).WithUsername("new_name").Build();

        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None)).ReturnsAsync(user);
        _repositoryMock
            .Setup(r => r.UpdateUsernameAsync(1, "new_name", Now, CancellationToken.None))
            .ReturnsAsync(updated);

        await CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = "new_name" },
            CancellationToken.None);

        user.UsernameChangedAt.Should().BeNull();
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("1starts_with_a_digit")]
    [InlineData("has space")]
    [InlineData("has-dash")]
    public async Task HandleAsync_WithAnInvalidShape_ShouldThrowInvalidUsernameException(string username)
    {
        Func<Task> act = () => CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = username },
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidUsernameException>();
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("ADMIN")]
    [InlineData("login")]
    public async Task HandleAsync_WithAForbiddenWord_ShouldThrowInvalidUsernameException(string username)
    {
        Func<Task> act = () => CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = username },
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidUsernameException>();
    }

    [Fact]
    public async Task HandleAsync_InsideTheCooldown_ShouldThrowConflict()
    {
        var user = new UserBuilder()
            .WithId(1)
            .WithUsername("old_name")
            .WithUsernameChangedAt(Now.AddDays(-5))
            .Build();

        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None)).ReturnsAsync(user);

        Func<Task> act = () => CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = "new_name" },
            CancellationToken.None);

        await act.Should().ThrowAsync<UsernameChangeCooldownException>()
            .WithMessage("Username can be changed once every 30 days. Days remaining: 25.");
    }

    [Fact]
    public async Task HandleAsync_AfterTheCooldown_ShouldAllowTheChange()
    {
        var user = new UserBuilder()
            .WithId(1)
            .WithUsername("old_name")
            .WithUsernameChangedAt(Now.AddDays(-30))
            .Build();
        var updated = new UserBuilder().WithId(1).WithUsername("new_name").Build();

        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None)).ReturnsAsync(user);
        _repositoryMock
            .Setup(r => r.UpdateUsernameAsync(1, "new_name", Now, CancellationToken.None))
            .ReturnsAsync(updated);

        var result = await CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = "new_name" },
            CancellationToken.None);

        result.Username.Should().Be("new_name");
    }

    [Fact]
    public async Task HandleAsync_WithTheCurrentHandle_ShouldBeANoOp()
    {
        var user = new UserBuilder().WithId(1).WithUsername("same_name").Build();

        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None)).ReturnsAsync(user);

        var result = await CreateHandler().HandleAsync(
            1,
            new UpdateUsernameModel { Username = "same_name" },
            CancellationToken.None);

        result.Username.Should().Be("same_name");
        user.UsernameChangedAt.Should().BeNull();
    }

    private UpdateUsernameHandler CreateHandler() =>
        new(_repositoryMock.Object, _timeProviderMock.Object);
}
