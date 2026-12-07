using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Domain.Models;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Auth;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Repositories;

public class UserRepositoryTests
{
    private static readonly DateTimeOffset CreatedAt = TestData.Timestamp;
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    // A low bcrypt factor keeps these repository tests fast; the work factor is
    // not what they assert.
    private readonly PasswordService _passwordService = new(workFactor: 4);

    public UserRepositoryTests()
    {
        _timeProviderMock.Setup(r => r.GetUtcNow()).Returns(CreatedAt);
    }

    [Fact]
    public async Task LoginAsync_ShouldTrimAndIgnoreTheCaseOfTheEmailAddress()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterAsync("alice@mail.com", "Secret123", CancellationToken.None);

        var user = await repository.LoginAsync("  ALICE@Mail.com  ", "Secret123", CancellationToken.None);

        user.Username.Should().Be("alice");
    }

    [Fact]
    public async Task LoginAsync_WithEmailAddressAndWrongPassword_ShouldThrow()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterAsync("alice@mail.com", "Secret123", CancellationToken.None);

        Func<Task> act = () => repository.LoginAsync("alice@mail.com", "WrongPassword", CancellationToken.None);

        await act.Should().ThrowAsync<InvalidUsernameOrPasswordException>();
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmailOrWrongPassword_ShouldUseTheSameMessage()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterAsync("alice@mail.com", "Secret123", CancellationToken.None);

        var unknown = await Record.ExceptionAsync(
            () => repository.LoginAsync("nobody@mail.com", "Secret123", CancellationToken.None));
        var wrong = await Record.ExceptionAsync(
            () => repository.LoginAsync("alice@mail.com", "WrongPassword", CancellationToken.None));

        unknown.Should().BeOfType<InvalidUsernameOrPasswordException>();
        wrong.Should().BeOfType<InvalidUsernameOrPasswordException>();
        unknown!.Message.Should().Be(wrong!.Message);
        unknown.Message.Should().Be("Invalid email or password.");
    }

    [Fact]
    public async Task RegisterWithUsernameAsync_WithExistingUsername_ShouldThrowUserExistsException()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterWithUsernameAsync("alice", "Secret123", "alice@mail.com", CancellationToken.None);

        Func<Task> act = () => repository.RegisterWithUsernameAsync(
            "ALICE", "OtherSecret", "other@mail.com", CancellationToken.None);

        (await act.Should().ThrowAsync<UserExistsException>())
            .WithMessage("This username is already taken.");
        (await context.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task UpdateRoleAsync_ShouldChangeOnlyTheRoleTheTimestampAndTheStamp()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterAsync("alice@mail.com", "Secret123", CancellationToken.None);
        var before = await context.Users.SingleAsync();
        var hash = before.PasswordHash;
        var stamp = before.SecurityStamp;

        _timeProviderMock.Setup(r => r.GetUtcNow()).Returns(CreatedAt.AddHours(1));

        await repository.UpdateRoleAsync(before.Id, UserRole.Admin, CancellationToken.None);

        context.ChangeTracker.Clear();
        var after = await context.Users.SingleAsync();
        after.Role.Should().Be(UserRole.Admin);
        after.Username.Should().Be(before.Username);
        after.Email.Should().Be(before.Email);
        after.PasswordHash.Should().Be(hash);
        after.SecurityStamp.Should().NotBe(stamp);
        after.UpdatedAt.Should().NotBeNull();
        after.UpdatedAt!.Value.Should().BeCloseTo(CreatedAt.AddHours(1), TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task UpdateRoleAsync_WithTheSameRole_ShouldKeepTheSecurityStamp()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var repository = CreateRepository(context);

        await repository.RegisterAsync("alice@mail.com", "Secret123", CancellationToken.None);
        var before = await context.Users.SingleAsync();

        await repository.UpdateRoleAsync(before.Id, UserRole.User, CancellationToken.None);

        context.ChangeTracker.Clear();
        var after = await context.Users.SingleAsync();
        after.SecurityStamp.Should().Be(before.SecurityStamp);
    }

    private UserRepository CreateRepository(ReviewServiceDbContext context) =>
        new(context, _passwordService, _timeProviderMock.Object);

    private static ReviewServiceDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ReviewServiceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ReviewServiceDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }
}
