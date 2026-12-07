using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the watchlist rules through the real HTTP pipeline: the use cases own
/// the item-existence check, the duplicate rule and the idempotent delete, while
/// the repository only persists. The aggregate carries the unique index on
/// (UserId, ItemId) behind the duplicate rule.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class WatchlistEndpointTests
{
    private const string OwnerUsername = "watchlist-owner";

    private const string OwnerPassword = "WatchlistOwner123!";

    private const string IntruderUsername = "watchlist-intruder";

    private const string IntruderPassword = "WatchlistIntruder123!";

    private readonly PostgresFixture _postgresFixture;

    public WatchlistEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task CreateWatchlist_WithUnknownItem_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        var response = await owner.PostAsJsonAsync("/watchlists", new { itemId = 987654321 });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateWatchlist_WithItemAlreadyWatchlisted_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);
        await AddToWatchlistAsync(owner, item.Id);

        var response = await owner.PostAsJsonAsync("/watchlists", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var stored = await owner.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        stored.Should().ContainSingle(q => q.ItemId == item.Id);
    }

    [Fact]
    public async Task CreateWatchlist_WithValidItem_ShouldReturnNoContentAndListIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);

        var response = await owner.PostAsJsonAsync("/watchlists", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var stored = await owner.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        var entry = stored.Should().ContainSingle().Subject;
        entry.ItemId.Should().Be(item.Id);
        entry.Item.Should().NotBeNull();
        entry.Item!.Name.Should().Be("Dune");
    }

    [Fact]
    public async Task CreateWatchlist_WhenAnotherUserWatchlistedTheSameItem_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        var item = await CreateItemAsync(factory);
        await AddToWatchlistAsync(owner, item.Id);

        // The unique index is on (UserId, ItemId), so another user may add it too.
        var response = await intruder.PostAsJsonAsync("/watchlists", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var ownerEntries = await owner.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        var intruderEntries = await intruder.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        ownerEntries.Should().ContainSingle(q => q.ItemId == item.Id);
        intruderEntries.Should().ContainSingle(q => q.ItemId == item.Id);
    }

    [Fact]
    public async Task CreateWatchlist_WhenAnonymous_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/watchlists", new { itemId = 1 });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteWatchlist_WhenOwned_ShouldReturnNoContentAndRemoveIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);
        await AddToWatchlistAsync(owner, item.Id);

        var response = await owner.DeleteAsync($"/watchlists/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var stored = await owner.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        stored.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteWatchlist_WhenMissing_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        var response = await owner.DeleteAsync("/watchlists/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteWatchlist_OwnedByAnotherUser_ShouldReturnNoContentAndKeepIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        var item = await CreateItemAsync(factory);
        await AddToWatchlistAsync(owner, item.Id);

        // The idempotent delete answers 204 without revealing or touching the row.
        var response = await intruder.DeleteAsync($"/watchlists/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var stored = await owner.GetFromJsonAsync<WatchlistViewModel[]>("/watchlists");
        stored.Should().ContainSingle(q => q.ItemId == item.Id);
    }

    private static async Task AddToWatchlistAsync(HttpClient client, long itemId)
    {
        var response = await client.PostAsJsonAsync("/watchlists", new { itemId });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static async Task<ItemViewModel> CreateItemAsync(ReviewServiceApiFactory factory)
    {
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

        return (await itemResponse.Content.ReadFromJsonAsync<ItemViewModel>())!;
    }

    private static async Task<HttpClient> CreateAdminClientAsync(ReviewServiceApiFactory factory)
    {
        return await LoginAsAsync(
            factory,
            ReviewServiceApiFactory.AdminEmail,
            ReviewServiceApiFactory.AdminPassword);
    }

    private static async Task<HttpClient> CreateUserClientAsync(
        ReviewServiceApiFactory factory,
        string handle,
        string password)
    {
        using var anonymous = factory.CreateClient();
        var email = $"{handle}@integration.test";

        var registration = await anonymous.PostAsJsonAsync("/users/register", new
        {
            password,
            email
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(email);

        return await LoginAsAsync(factory, email, password);
    }

    private static async Task<HttpClient> LoginAsAsync(
        ReviewServiceApiFactory factory,
        string email,
        string password)
    {
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/users/login", new { email, password });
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
