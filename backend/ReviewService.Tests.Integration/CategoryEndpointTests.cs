using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the category rules through the real HTTP pipeline: the use cases own
/// the checks, the repositories only persist, and PostgreSQL enforces the
/// unique index and the RESTRICT foreign key behind them.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class CategoryEndpointTests
{
    private readonly PostgresFixture _postgresFixture;

    public CategoryEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task CreateCategory_WithDuplicateName_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var first = await admin.PostAsJsonAsync("/categories", new { name = "Movies" });
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        // The uniqueness rule ignores case, so this is the same name.
        var duplicate = await admin.PostAsJsonAsync("/categories", new { name = "movies" });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task DeleteCategory_WithItems_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var categoryResponse = await admin.PostAsJsonAsync("/categories", new { name = "Movies" });
        categoryResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryViewModel>();

        var itemResponse = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId = category!.Id
        });
        itemResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var deleteResponse = await admin.DeleteAsync($"/categories/{category.Id}");

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var stillThere = await admin.GetAsync($"/categories/{category.Id}");
        stillThere.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteCategory_WhenMissing_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.DeleteAsync("/categories/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UpdateCategory_WhenMissing_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.PutAsJsonAsync("/categories/987654321", new { name = "Movies" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<HttpClient> CreateAdminClientAsync(ReviewServiceApiFactory factory)
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/users/login", new
        {
            email = ReviewServiceApiFactory.AdminEmail,
            password = ReviewServiceApiFactory.AdminPassword
        });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>();

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        return client;
    }

    // The login response keeps the snake_case field names of the token pair.
    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
