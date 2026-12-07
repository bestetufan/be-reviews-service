using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the review rules through the real HTTP pipeline: the use cases own the
/// not-found decision, the ownership scope and the idempotent delete, while the
/// repository only persists. Review has no unique index, so the only database
/// rule behind the aggregate is the foreign key to the item.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ReviewEndpointTests
{
    private const string OwnerUsername = "review-owner";

    private const string OwnerPassword = "ReviewOwner123!";

    private const string IntruderUsername = "review-intruder";

    private const string IntruderPassword = "ReviewIntruder123!";

    private readonly PostgresFixture _postgresFixture;

    public ReviewEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task GetReview_WhenMissing_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/reviews/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateReview_WithUnknownItem_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        // No handler-side item check: the foreign key rejects the row and the
        // exception handler keeps answering 400.
        var response = await owner.PostAsJsonAsync("/reviews", new
        {
            title = "Still holds up",
            review = "A patient science-fiction epic.",
            rating = 5,
            itemId = 987654321
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateReview_WhenMissing_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        var response = await owner.PutAsJsonAsync("/reviews/987654321", new
        {
            title = "Updated title",
            review = "Updated review",
            rating = 2
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateReview_OwnedByAnotherUser_ShouldReturnNotFoundAndLeaveItUnchanged()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        var review = await CreateReviewAsync(factory, owner);

        var response = await intruder.PutAsJsonAsync($"/reviews/{review.Id}", new
        {
            title = "Hijacked title",
            review = "Hijacked review",
            rating = 1
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var anonymous = factory.CreateClient();
        var stored = await anonymous.GetFromJsonAsync<ReviewViewModel>($"/reviews/{review.Id}");
        stored!.Title.Should().Be("Still holds up");
        stored.Rating.Should().Be(5);
        stored.UserId.Should().Be(review.UserId);
    }

    [Fact]
    public async Task UpdateReview_WhenOwned_ShouldReturnNoContentAndPersistOnlyEditableFields()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var review = await CreateReviewAsync(factory, owner);

        var response = await owner.PutAsJsonAsync($"/reviews/{review.Id}", new
        {
            title = "Updated title",
            review = "Updated review",
            rating = 2
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var anonymous = factory.CreateClient();
        var stored = await anonymous.GetFromJsonAsync<ReviewViewModel>($"/reviews/{review.Id}");
        stored!.Title.Should().Be("Updated title");
        stored.Review.Should().Be("Updated review");
        stored.Rating.Should().Be(2);
        stored.UserId.Should().Be(review.UserId);
        stored.ItemId.Should().Be(review.ItemId);
    }

    [Fact]
    public async Task DeleteReview_WhenOwned_ShouldReturnNoContentAndRemoveIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        var review = await CreateReviewAsync(factory, owner);

        var response = await owner.DeleteAsync($"/reviews/{review.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var anonymous = factory.CreateClient();
        var stored = await anonymous.GetAsync($"/reviews/{review.Id}");
        stored.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteReview_WhenMissing_ShouldReturnNoContent()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);

        var response = await owner.DeleteAsync("/reviews/987654321");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteReview_OwnedByAnotherUser_ShouldReturnNoContentAndKeepIt()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var owner = await CreateUserClientAsync(factory, OwnerUsername, OwnerPassword);
        using var intruder = await CreateUserClientAsync(factory, IntruderUsername, IntruderPassword);
        var review = await CreateReviewAsync(factory, owner);

        // The idempotent delete answers 204 without revealing or touching the row.
        var response = await intruder.DeleteAsync($"/reviews/{review.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var anonymous = factory.CreateClient();
        var stored = await anonymous.GetFromJsonAsync<ReviewViewModel>($"/reviews/{review.Id}");
        stored!.Title.Should().Be("Still holds up");
        stored.UserId.Should().Be(review.UserId);
    }

    private static async Task<ReviewViewModel> CreateReviewAsync(
        ReviewServiceApiFactory factory,
        HttpClient owner)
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
        var item = await itemResponse.Content.ReadFromJsonAsync<ItemViewModel>();

        var reviewResponse = await owner.PostAsJsonAsync("/reviews", new
        {
            title = "Still holds up",
            review = "A patient science-fiction epic.",
            rating = 5,
            itemId = item!.Id
        });
        reviewResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        return (await reviewResponse.Content.ReadFromJsonAsync<ReviewViewModel>())!;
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
