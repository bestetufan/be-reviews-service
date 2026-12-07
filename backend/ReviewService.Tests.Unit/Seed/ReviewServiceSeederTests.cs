using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Auth;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Infrastructure.Seed;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Seed;

public class ReviewServiceSeederTests
{
    private static readonly DateTimeOffset SeededAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<ILogger<ReviewServiceSeeder>> _loggerMock = new();

    public ReviewServiceSeederTests()
    {
        _timeProviderMock.Setup(q => q.GetUtcNow()).Returns(SeededAt);
    }

    [Fact]
    public async Task SeedAsync_OnEmptyDatabase_ShouldInsertCategoriesItemsAndDemoUser()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);

        await CreateSeeder(context).SeedAsync();

        var categories = await context.Categories.ToListAsync();
        categories.Should().HaveCount(6);
        categories.Select(q => q.Name).Should()
            .BeEquivalentTo("Series", "Movies", "Anime", "Books", "Games", "POIs");

        var items = await context.Items.Include(q => q.Category).ToListAsync();
        items.Should().HaveCount(11);
        items.Should().OnlyContain(q => q.Category != null);
        items.ToDictionary(q => q.Name, q => q.Category!.Name)
            .Should()
            .BeEquivalentTo(new Dictionary<string, string>
            {
                ["Dune"] = "Movies",
                ["Heat"] = "Movies",
                ["Spirited Away"] = "Movies",
                ["The Bear"] = "Series",
                ["Severance"] = "Series",
                ["The Hobbit"] = "Books",
                ["Dune Messiah"] = "Books",
                ["Hades"] = "Games",
                ["Outer Wilds"] = "Games",
                ["Sagrada Família"] = "POIs",
                ["Machu Picchu"] = "POIs"
            });

        var dune = items.Single(q => q.Name == "Dune");
        dune.Category!.Name.Should().Be("Movies");
        dune.Description.Should().NotBeNullOrWhiteSpace();
        dune.ReleaseDate.Should().Be(new DateTimeOffset(2021, 10, 22, 0, 0, 0, TimeSpan.Zero));

        var machuPicchu = items.Single(q => q.Name == "Machu Picchu");
        machuPicchu.Category!.Name.Should().Be("POIs");
        machuPicchu.ReleaseDate.Should().BeNull();

        // Genres are shared rows: the two Dune entries and Severance all point
        // at the same Sci-Fi row instead of storing the name per item.
        (await context.Genres.CountAsync()).Should().Be(14);
        (await context.ItemGenres.CountAsync()).Should().Be(22);

        var duneGenres = await context.ItemGenres
            .Where(q => q.ItemId == dune.Id)
            .OrderBy(q => q.Position)
            .Select(q => q.Genre!.Name)
            .ToListAsync();
        duneGenres.Should().Equal("Sci-Fi", "Adventure");

        var user = await context.Users.SingleAsync();
        user.Username.Should().Be(ReviewServiceSeeder.DemoUsername);
        user.Email.Should().Be(ReviewServiceSeeder.DemoEmail);

        var userRepository = CreateUserRepository(context);
        var loggedIn = await userRepository.LoginAsync(
            ReviewServiceSeeder.DemoEmail,
            ReviewServiceSeeder.DemoPassword,
            CancellationToken.None);
        loggedIn.Email.Should().Be(ReviewServiceSeeder.DemoEmail);
        loggedIn.IsEmailConfirmed.Should().BeTrue();

        Func<Task> wrongPassword = () => userRepository.LoginAsync(
            ReviewServiceSeeder.DemoEmail,
            "not-the-password",
            CancellationToken.None);
        await wrongPassword.Should().ThrowAsync<InvalidUsernameOrPasswordException>();
    }

    [Fact]
    public async Task SeedAsync_CalledTwice_ShouldNotDuplicateData()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        var seeder = CreateSeeder(context);

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        (await context.Categories.CountAsync()).Should().Be(6);
        (await context.Items.CountAsync()).Should().Be(11);
        (await context.Genres.CountAsync()).Should().Be(14);
        (await context.ItemGenres.CountAsync()).Should().Be(22);
        (await context.Users.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task SeedAsync_WithExistingCategoryAndItem_ShouldKeepThem()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);

        var movies = new CategoryBuilder()
            .WithName("Movies")
            .WithCreatedAt(SeededAt.AddDays(-10))
            .Build();
        context.Categories.Add(movies);
        await context.SaveChangesAsync();

        context.Items.Add(new ItemBuilder()
            .WithName("Dune")
            .WithDescription("My own description")
            .InCategory(movies.Id)
            .WithCreatedAt(SeededAt.AddDays(-10))
            .Build());
        await context.SaveChangesAsync();

        await CreateSeeder(context).SeedAsync();

        var categories = await context.Categories.ToListAsync();
        categories.Should().HaveCount(6);
        categories.Single(q => q.Name == "Movies").CreatedAt.Should().Be(SeededAt.AddDays(-10));

        var dune = await context.Items.SingleAsync(q => q.Name == "Dune");
        dune.Description.Should().Be("My own description");
        (await context.Items.CountAsync()).Should().Be(11);
    }

    private ReviewServiceSeeder CreateSeeder(
        ReviewServiceDbContext context,
        UserRepository? userRepository = null) =>
        new(
            context,
            userRepository ?? CreateUserRepository(context),
            _timeProviderMock.Object,
            _loggerMock.Object);

    private UserRepository CreateUserRepository(ReviewServiceDbContext context) =>
        new(context, new PasswordService(workFactor: 4), _timeProviderMock.Object);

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
