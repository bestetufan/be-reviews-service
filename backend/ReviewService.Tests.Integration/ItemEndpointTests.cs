using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the item rules through the real HTTP pipeline: the use cases own the
/// checks and the idempotent delete, PostgreSQL enforces the per-category unique
/// index and the category foreign key behind them, and the controller keeps the
/// admin-only writes.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ItemEndpointTests
{
    private const string ReviewerUsername = "item-reviewer";

    private const string ReviewerPassword = "Reviewer123!";

    private const string ReviewerEmail = "item-reviewer@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public ItemEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task GetItem_WhenMissing_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.GetAsync("/items/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateItem_WithDuplicateName_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Dune", categoryId);

        // The uniqueness rule ignores case, so this is the same name.
        var duplicate = await admin.PostAsJsonAsync("/items", new
        {
            name = "dune",
            categoryId
        });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateItem_WithSameNameInAnotherCategory_ShouldCreateIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var gamesId = await CreateCategoryAsync(admin, "Games");
        var seriesId = await CreateCategoryAsync(admin, "Series");

        // A work can be a game and a series: the name is unique per category,
        // not across the catalogue.
        var gameId = await CreateItemAsync(admin, "The Walking Dead", gamesId);
        var seriesItemId = await CreateItemAsync(admin, "The Walking Dead", seriesId);

        gameId.Should().NotBe(seriesItemId);

        var game = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{gameId}");
        var series = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{seriesItemId}");

        game!.Name.Should().Be("The Walking Dead");
        game.CategoryId.Should().Be(gamesId);
        series!.Name.Should().Be("The Walking Dead");
        series.CategoryId.Should().Be(seriesId);
    }

    [Fact]
    public async Task CreateItem_WithMissingCategory_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        // There is no handler-side category check: the foreign key is the rule.
        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId = 987654321
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateItem_WhenMissing_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var response = await admin.PutAsJsonAsync("/items/987654321", new
        {
            name = "Dune",
            categoryId
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateItem_WithDuplicateName_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Dune", categoryId);
        var aliensId = await CreateItemAsync(admin, "Aliens", categoryId);

        var response = await admin.PutAsJsonAsync($"/items/{aliensId}", new
        {
            name = "dune",
            categoryId
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task UpdateItem_WithNameOfAnItemInAnotherCategory_ShouldSucceed()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var moviesId = await CreateCategoryAsync(admin, "Movies");
        var seriesId = await CreateCategoryAsync(admin, "Series");

        await CreateItemAsync(admin, "Dune", moviesId);
        var seriesItemId = await CreateItemAsync(admin, "The Walking Dead", seriesId);

        var response = await admin.PutAsJsonAsync($"/items/{seriesItemId}", new
        {
            name = "Dune",
            categoryId = seriesId
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updated = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{seriesItemId}");
        updated!.Name.Should().Be("Dune");
        updated.CategoryId.Should().Be(seriesId);
    }

    [Fact]
    public async Task DeleteItem_WhenMissing_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.DeleteAsync("/items/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteItem_WithExistingItem_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");
        var itemId = await CreateItemAsync(admin, "Dune", categoryId);

        var deleteResponse = await admin.DeleteAsync($"/items/{itemId}");

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getResponse = await admin.GetAsync($"/items/{itemId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteItem_AsRegularUser_ShouldReturnForbidden()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var reviewer = await CreateReviewerClientAsync(factory);

        var response = await reviewer.DeleteAsync("/items/1");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateItem_WithImageUrl_ShouldReturnAndServeTheStoredAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");
        const string imageUrl = "https://image.tmdb.org/t/p/w500/poster.jpg";

        var created = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            imageUrl
        });

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await created.Content.ReadFromJsonAsync<ItemViewModel>();
        item!.ImageUrl.Should().Be(imageUrl);

        var fetched = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{item.Id}");
        fetched!.ImageUrl.Should().Be(imageUrl);
    }

    [Fact]
    public async Task CreateItem_WithNonHttpImageUrl_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        // Only absolute http(s) addresses are stored: a script or inline-data
        // address would be rendered into the poster panel as-is.
        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            imageUrl = "javascript:alert('nope')"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateItem_WithBlankImageUrl_ShouldClearTheStoredAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var created = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            imageUrl = "https://image.tmdb.org/t/p/w500/poster.jpg"
        });
        var item = await created.Content.ReadFromJsonAsync<ItemViewModel>();

        var response = await admin.PutAsJsonAsync($"/items/{item!.Id}", new
        {
            name = "Dune",
            categoryId,
            imageUrl = ""
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var fetched = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{item.Id}");
        fetched!.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task GetItems_ShouldListTheNewestItemFirst()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        await CreateItemAsync(admin, "Older", categoryId);
        var newestId = await CreateItemAsync(admin, "Newer", categoryId);

        var items = await admin.GetFromJsonAsync<List<ItemViewModel>>("/items?pageIndex=1&pageSize=10");

        items!.Should().HaveCount(2);
        items![0].Id.Should().Be(newestId);
        items[0].Name.Should().Be("Newer");
    }

    [Fact]
    public async Task CountItems_ShouldApplySearchAndCategoryFilters()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        using var anonymous = factory.CreateClient();
        var moviesId = await CreateCategoryAsync(admin, "Movies");
        var booksId = await CreateCategoryAsync(admin, "Books");

        await CreateItemAsync(admin, "Dune", moviesId);
        await CreateItemAsync(admin, "Dune Part Two", moviesId);
        await CreateItemAsync(admin, "Dune: The Novel", booksId);

        var response = await anonymous.GetAsync($"/items/count?search=Dune&categoryId={moviesId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<int>()).Should().Be(2);
    }

    [Fact]
    public async Task CreateItem_WithDescriptionAtTheLimit_ShouldBeAccepted()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");
        var description = new string('a', 200);

        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            description
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await response.Content.ReadFromJsonAsync<ItemViewModel>();
        item!.Description.Should().Be(description);
    }

    [Fact]
    public async Task CreateItem_WithDescriptionOverTheLimit_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            description = new string('a', 201)
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateItem_WithGenres_ShouldTrimAndCollapseDuplicates()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            genres = new[] { "Sci-Fi", " Drama ", "sci-fi", "  " }
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await response.Content.ReadFromJsonAsync<ItemViewModel>();
        item!.Genres.Should().Equal("Sci-Fi", "Drama");
    }

    [Fact]
    public async Task CreateItem_WithCaseAndAccentVariantOfExistingGenre_ShouldReuseIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var firstItem = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            genres = new[] { "Çizgi Roman" }
        });
        firstItem.StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune Messiah",
            categoryId,
            genres = new[] { "cizgi roman" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await response.Content.ReadFromJsonAsync<ItemViewModel>();
        item!.Genres.Should().Equal("Çizgi Roman");
        (await admin.GetFromJsonAsync<GenreViewModel[]>("/genres"))
            .Should().ContainSingle(genre => genre.Name == "Çizgi Roman");
    }

    [Fact]
    public async Task CreateItem_WithTooManyGenres_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var response = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            genres = Enumerable.Range(1, 11).Select(index => $"genre {index}").ToArray()
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateItem_ShouldReplaceTheGenreList()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var created = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId,
            genres = new[] { "Sci-Fi" }
        });
        var item = await created.Content.ReadFromJsonAsync<ItemViewModel>();

        var response = await admin.PutAsJsonAsync($"/items/{item!.Id}", new
        {
            name = "Dune",
            categoryId,
            genres = new[] { "Drama", "Adventure" }
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var updated = await admin.GetFromJsonAsync<ItemViewModel>($"/items/{item.Id}");
        updated!.Genres.Should().Equal("Drama", "Adventure");
    }

    private static async Task<HttpClient> CreateAdminClientAsync(ReviewServiceApiFactory factory)
    {
        var token = await LoginAsync(
            factory,
            ReviewServiceApiFactory.AdminEmail,
            ReviewServiceApiFactory.AdminPassword);

        return ClientWithToken(factory, token);
    }

    private static async Task<HttpClient> CreateReviewerClientAsync(ReviewServiceApiFactory factory)
    {
        using var anonymous = factory.CreateClient();

        var registration = await anonymous.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        var token = await LoginAsync(factory, ReviewerEmail, ReviewerPassword);

        return ClientWithToken(factory, token);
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

    private static HttpClient ClientWithToken(ReviewServiceApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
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
