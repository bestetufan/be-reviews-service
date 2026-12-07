using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReviewService.Domain.Entities;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Repositories;

public class ItemRepositoryTests
{
    [Fact]
    public async Task GetByCategoryIdAsync_ShouldReturnOnlyItemsOfGivenCategory()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);

        var movies = await SeedCategoryAsync(context, "Movies");
        var books = await SeedCategoryAsync(context, "Books");
        await SeedItemAsync(context, movies.Id, "Dune");
        await SeedItemAsync(context, books.Id, "The Hobbit");

        var repository = new ItemRepository(context);

        var result = await repository.GetByCategoryIdAsync(movies.Id, CancellationToken.None);

        result.Should().ContainSingle();
        result.Single().Name.Should().Be("Dune");
        result.Single().Category!.Name.Should().Be("Movies");
    }

    private static ReviewServiceDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ReviewServiceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ReviewServiceDbContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    private static async Task<Category> SeedCategoryAsync(ReviewServiceDbContext context, string name)
    {
        var category = new CategoryBuilder().WithName(name).Build();
        context.Categories.Add(category);
        await context.SaveChangesAsync();
        return category;
    }

    private static async Task<Item> SeedItemAsync(
        ReviewServiceDbContext context,
        long categoryId,
        string name)
    {
        var item = new ItemBuilder().WithName(name).InCategory(categoryId).Build();
        context.Items.Add(item);
        await context.SaveChangesAsync();
        return item;
    }
}
