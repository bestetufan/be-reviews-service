using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using ReviewService.Application.Models;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Tests.Integration;

[Collection(PostgreSqlCollection.Name)]
public class GenreEndpointTests
{
    private const string RegularUsername = "genre-manager-test";

    private const string RegularPassword = "GenreTest123!";

    private const string RegularEmail = "genre-manager-test@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public GenreEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task CreateGenre_ShouldTrimNameAndReturnUsageCount()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.PostAsJsonAsync("/genres", new { name = "  Sci-Fi  " });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        var genre = await response.Content.ReadFromJsonAsync<GenreManagementViewModel>();
        genre!.Name.Should().Be("Sci-Fi");
        genre.ItemCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateGenre_WithCaseAndAccentInsensitiveDuplicate_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        (await admin.PostAsJsonAsync("/genres", new { name = "Café" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        var duplicate = await admin.PostAsJsonAsync("/genres", new { name = "cafe" });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await duplicate.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Detail.Should().Contain("already exists");
    }

    [Fact]
    public async Task RenameGenre_WithCaseAndAccentInsensitiveDuplicate_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        await admin.PostAsJsonAsync("/genres", new { name = "Café" });
        var created = await admin.PostAsJsonAsync("/genres", new { name = "Drama" });
        var genre = await created.Content.ReadFromJsonAsync<GenreManagementViewModel>();

        var response = await admin.PutAsJsonAsync($"/genres/{genre!.Id}", new { name = "cafe" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await admin.GetFromJsonAsync<GenreManagementViewModel>($"/genres/manage/{genre.Id}"))!
            .Name.Should().Be("Drama");
    }

    [Fact]
    public async Task UpdateGenre_ShouldKeepExistingItemGenreRelations()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin);

        var itemResponse = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            genres = new[] { "Sci-Fi" }
        });
        var item = await itemResponse.Content.ReadFromJsonAsync<ItemViewModel>();
        var genres = await admin.GetFromJsonAsync<GenreManagementViewModel[]>("/genres/manage");
        var genreId = genres!.Single(genre => genre.Name == "Sci-Fi").Id;

        var renamed = await admin.PutAsJsonAsync($"/genres/{genreId}", new { name = "Science Fiction" });

        renamed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var updatedItem = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{item!.Id}");
        updatedItem!.Genres.Should().Equal("Science Fiction");
    }

    [Fact]
    public async Task DeleteGenre_UsedByTwoItems_ShouldReturnConflictWithItemCount()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin);

        await CreateItemAsync(admin, "Dune", categoryId, "Sci-Fi");
        await CreateItemAsync(admin, "Dune Messiah", categoryId, "Sci-Fi");
        var genres = await admin.GetFromJsonAsync<GenreManagementViewModel[]>("/genres/manage");
        var genreId = genres!.Single(genre => genre.Name == "Sci-Fi").Id;

        var response = await admin.DeleteAsync($"/genres/{genreId}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Detail.Should().Be(GenreHasItemsException.DefaultMessage);
        (await admin.GetAsync($"/genres/manage/{genreId}")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteUnusedGenre_ShouldRemoveIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var created = await admin.PostAsJsonAsync("/genres", new { name = "Unused" });
        var genre = await created.Content.ReadFromJsonAsync<GenreManagementViewModel>();
        var deleted = await admin.DeleteAsync($"/genres/{genre!.Id}");

        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var remaining = await admin.GetFromJsonAsync<GenreManagementViewModel[]>("/genres/manage");
        remaining.Should().NotContain(entry => entry.Id == genre.Id);
    }

    [Fact]
    public async Task ManageEndpoints_WithoutAdminAuthorization_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        (await anonymous.GetAsync("/genres/manage")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsJsonAsync("/genres", new { name = "Sci-Fi" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var registration = await anonymous.PostAsJsonAsync("/users/register", new
        {
            password = RegularPassword,
            email = RegularEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await factory.ConfirmEmailAsync(RegularEmail);
        using var regularUser = await CreateUserClientAsync(factory);

        (await regularUser.GetAsync("/genres/manage")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await regularUser.PostAsJsonAsync("/genres", new { name = "Sci-Fi" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateGenre_WithBlankName_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.PostAsJsonAsync("/genres", new { name = "   " });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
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
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        return client;
    }

    private static async Task<HttpClient> CreateUserClientAsync(ReviewServiceApiFactory factory)
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync("/users/login", new
        {
            email = RegularEmail,
            password = RegularPassword
        });
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>();

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        return client;
    }

    private static async Task<long> CreateCategoryAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/categories", new { name = "Movies" });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var category = await response.Content.ReadFromJsonAsync<CategoryViewModel>();
        return category!.Id;
    }

    private static async Task CreateItemAsync(
        HttpClient admin,
        string name,
        long categoryId,
        string genre)
    {
        var response = await admin.PostAsJsonAsync("/items", new
        {
            name,
            categoryId,
            genres = new[] { genre }
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
