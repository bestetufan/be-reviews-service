using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives user-defined lists through the real HTTP pipeline. The use cases own
/// the owner scope, the item-existence check and the duplicate rule; the
/// aggregate carries unique indexes on (UserId, Name) and (UserListId, ItemId)
/// behind those rules.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class UserListEndpointTests
{
    private const string OwnerUsername = "listowner";

    private const string OwnerPassword = "ListOwner123!";

    private const string IntruderUsername = "listintruder";

    private const string IntruderPassword = "ListIntruder123!";

    private readonly PostgresFixture _postgresFixture;

    public UserListEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task CreateList_WithValidName_ShouldReturnItOnMyLists()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        var response = await owner.PostAsJsonAsync("/lists", new { name = "Favorites" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var lists = await owner.GetFromJsonAsync<UserListViewModel[]>("/lists");
        var list = lists.Should().ContainSingle().Subject;
        list.Name.Should().Be("Favorites");
        list.ItemCount.Should().Be(0);
    }

    [Fact]
    public async Task CreateList_WithTheSameNameForTheSameUser_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        await CreateListAsync(owner, "Favorites");

        var response = await owner.PostAsJsonAsync("/lists", new { name = "Favorites" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CreateList_WithTheSameNameForAnotherUser_ShouldSucceed()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        await CreateListAsync(owner, "Favorites");

        // Names are unique per owner, not site-wide.
        var response = await intruder.PostAsJsonAsync("/lists", new { name = "Favorites" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateList_WhenAnonymous_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.PostAsJsonAsync("/lists", new { name = "Favorites" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddItem_WithValidItem_ShouldAppearOnTheList()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);
        var list = await CreateListAsync(owner, "Favorites");

        var response = await owner.PostAsJsonAsync($"/lists/{list.Id}/items", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var lists = await owner.GetFromJsonAsync<UserListViewModel[]>("/lists");
        var stored = lists.Should().ContainSingle().Subject;
        var entry = stored.Items.Should().ContainSingle().Subject;
        entry.ItemId.Should().Be(item.Id);
        entry.Name.Should().Be("Dune");
    }

    [Fact]
    public async Task AddItem_TwiceToTheSameList_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);
        var list = await CreateListAsync(owner, "Favorites");
        await AddItemAsync(owner, list.Id, item.Id);

        var response = await owner.PostAsJsonAsync($"/lists/{list.Id}/items", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task AddItem_ToAnotherUsersList_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        var item = await CreateItemAsync(factory);
        var list = await CreateListAsync(owner, "Favorites");

        var response = await intruder.PostAsJsonAsync($"/lists/{list.Id}/items", new { itemId = item.Id });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var lists = await owner.GetFromJsonAsync<UserListViewModel[]>("/lists");
        lists.Should().ContainSingle().Which.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveItem_WhenOwned_ShouldReturnNoContentAndRemoveIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var item = await CreateItemAsync(factory);
        var list = await CreateListAsync(owner, "Favorites");
        await AddItemAsync(owner, list.Id, item.Id);

        var response = await owner.DeleteAsync($"/lists/{list.Id}/items/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var lists = await owner.GetFromJsonAsync<UserListViewModel[]>("/lists");
        lists.Should().ContainSingle().Which.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task UpdateList_WithANewName_ShouldRenameIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var list = await CreateListAsync(owner, "Favorites");

        var response = await owner.PutAsJsonAsync($"/lists/{list.Id}", new { name = "All-time favorites" });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var lists = await owner.GetFromJsonAsync<UserListViewModel[]>("/lists");
        lists.Should().ContainSingle().Which.Name.Should().Be("All-time favorites");
    }

    [Fact]
    public async Task DeleteList_WhenOwned_ShouldReturnNoContentAndRemoveIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var list = await CreateListAsync(owner, "Favorites");

        var response = await owner.DeleteAsync($"/lists/{list.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.GetFromJsonAsync<UserListViewModel[]>("/lists")).Should().BeEmpty();
    }

    [Fact]
    public async Task PublicProfile_ShouldNotExposeTheEmailAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var profile = await GetOwnProfileAsync(owner);
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync($"/users/{profile.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();
        body.Should().NotContain("@integration.test");

        var publicProfile = await response.Content.ReadFromJsonAsync<PublicUserProfileViewModel>();
        publicProfile!.Username.Should().Be(OwnerUsername);
        publicProfile.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task PublicProfile_ShouldListTheUsersListsWatchlistAndReviews()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var profile = await GetOwnProfileAsync(owner);
        var item = await CreateItemAsync(factory);
        var list = await CreateListAsync(owner, "Favorites");
        await AddItemAsync(owner, list.Id, item.Id);

        var watchlist = await owner.PostAsJsonAsync("/watchlists", new { itemId = item.Id });
        watchlist.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var review = await owner.PostAsJsonAsync("/reviews", new
        {
            title = "Great",
            review = "Still great.",
            rating = 5,
            itemId = item.Id
        });
        review.StatusCode.Should().Be(HttpStatusCode.Created);

        using var anonymous = factory.CreateClient();

        var lists = await anonymous.GetFromJsonAsync<UserListViewModel[]>($"/users/{profile.Id}/lists");
        lists.Should().ContainSingle().Which.Items.Should().ContainSingle();

        var watchlists = await anonymous.GetFromJsonAsync<WatchlistViewModel[]>($"/users/{profile.Id}/watchlists");
        watchlists.Should().ContainSingle().Which.ItemId.Should().Be(item.Id);

        var reviews = await anonymous.GetFromJsonAsync<ReviewViewModel[]>($"/users/{profile.Id}/reviews");
        reviews.Should().ContainSingle().Which.UserId.Should().Be(profile.Id);
    }

    [Fact]
    public async Task PublicProfile_WithAnUnknownId_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/users/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<UserListViewModel> CreateListAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/lists", new { name });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<UserListViewModel>())!;
    }

    private static async Task AddItemAsync(HttpClient client, long listId, long itemId)
    {
        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { itemId });
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static async Task<UserProfileViewModel> GetOwnProfileAsync(HttpClient client)
    {
        return (await client.GetFromJsonAsync<UserProfileViewModel>("/users/me"))!;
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

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
