using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the administrator's item picker over HTTP. The endpoint is anonymous
/// like the catalogue listing, but it only ever returns the two fields a choice
/// needs, so a keystroke cannot pull descriptions or genres across the wire.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ItemOptionSearchEndpointTests
{
    private readonly PostgresFixture _postgresFixture;

    public ItemOptionSearchEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task SearchItemOptions_ShouldLeadWithPrefixMatchesThenAlphabetical()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Dune", moviesId);
        await CreateItemAsync(admin, "Dune Part Two", moviesId);
        await CreateItemAsync(admin, "Beyond Dune", moviesId);
        await CreateItemAsync(admin, "Blue Velvet", moviesId);

        var response = await anonymous.GetAsync("/items/search?q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var options = await response.Content.ReadFromJsonAsync<List<ItemOptionViewModel>>();

        // The names that start with the term come first, alphabetically among
        // themselves; a name that only contains the term follows.
        options!.Select(option => option.Name).Should().Equal(
            "Dune", "Dune Part Two", "Beyond Dune");
        options.Should().OnlyContain(option => option.CategoryName == "Movies");
    }

    [Fact]
    public async Task SearchItemOptions_ShouldTreatWildcardsAsLiteralText()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "100% Wolf", moviesId);
        await CreateItemAsync(admin, "100 Wolves", moviesId);
        await CreateItemAsync(admin, "Wolf", moviesId);

        // "%" is a LIKE wildcard; escaped, it only matches the real percent sign.
        var response = await anonymous.GetAsync(
            $"/items/search?q={Uri.EscapeDataString("100%")}");

        var options = await response.Content.ReadFromJsonAsync<List<ItemOptionViewModel>>();

        options!.Select(option => option.Name).Should().Equal("100% Wolf");
    }

    [Fact]
    public async Task SearchItemOptions_WithSingleCharacter_ShouldReturnNothing()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Dune", moviesId);

        var response = await anonymous.GetAsync("/items/search?q=d");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var options = await response.Content.ReadFromJsonAsync<List<ItemOptionViewModel>>();

        options.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchItemOptions_ShouldRespectTheLimit()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Dune", moviesId);
        await CreateItemAsync(admin, "Dune Part Two", moviesId);

        var response = await anonymous.GetAsync("/items/search?q=dune&limit=1");

        var options = await response.Content.ReadFromJsonAsync<List<ItemOptionViewModel>>();

        options.Should().ContainSingle().Which.Name.Should().Be("Dune");
    }

    [Fact]
    public async Task SearchItemOptions_ShouldNeverExposeMoreThanThePickerNeeds()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");

        await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId = moviesId,
            description = "A secret description"
        });

        var response = await anonymous.GetAsync("/items/search?q=dune");
        var json = await response.Content.ReadAsStringAsync();

        json.Should().Contain("Dune").And.Contain("categoryName");
        json.Should().NotContain("secret description")
            .And.NotContain("description")
            .And.NotContain("genres");
    }

    private static async Task<HttpClient> CreateAdminClientAsync(ReviewServiceApiFactory factory)
    {
        var token = await LoginAsync(
            factory,
            ReviewServiceApiFactory.AdminEmail,
            ReviewServiceApiFactory.AdminPassword);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private static async Task<string> LoginAsync(
        ReviewServiceApiFactory factory,
        string email,
        string password)
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/users/login", new { email, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>();

        return tokens!.AccessToken;
    }

    private static async Task<long> CreateCategoryAsync(HttpClient admin, string name)
    {
        var response = await admin.PostAsJsonAsync("/categories", new { name });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var category = await response.Content.ReadFromJsonAsync<CategoryViewModel>();

        return category!.Id;
    }

    private static async Task<long> CreateItemAsync(HttpClient admin, string name, long categoryId)
    {
        var response = await admin.PostAsJsonAsync("/items", new { name, categoryId });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var item = await response.Content.ReadFromJsonAsync<ItemViewModel>();

        return item!.Id;
    }

    // The login response keeps the snake_case field names of the token pair.
    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
