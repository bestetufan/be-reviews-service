using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Repositories;

/// <summary>
/// The excluded-id branch of the uniqueness check is not reached by the
/// endpoint tests, so it keeps one focused repository test.
/// </summary>
public class CategoryRepositoryTests
{
    [Fact]
    public async Task AnyByNameAsync_WithExcludedId_ShouldIgnoreThatRow()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);

        var books = new CategoryBuilder().WithName("Books").Build();
        context.Categories.Add(books);
        await context.SaveChangesAsync();

        var repository = new CategoryRepository(context);

        var result = await repository.AnyByNameAsync("books", books.Id, CancellationToken.None);

        result.Should().BeFalse();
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
}
