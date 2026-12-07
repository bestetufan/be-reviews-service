using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Infrastructure;

namespace ReviewService.Tests.Integration;

/// <summary>
/// End-to-end tests that drive the real HTTP pipeline (routing, model binding,
/// authentication, authorization, handlers, repositories and EF Core) instead of
/// calling controllers with faked repositories. The collection serializes tests
/// that share the same PostgreSQL database.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ReviewServiceIntegrationTests
{
    private const string ReviewerUsername = "reviewer";

    private const string ReviewerPassword = "Reviewer123!";

    private const string ReviewerEmail = "reviewer@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public ReviewServiceIntegrationTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task BrowseAndReviewJourney_ShouldWorkThroughTheHttpPipeline()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var anonymous = factory.CreateClient();
        using var reviewer = factory.CreateClient();

        var registration = await reviewer.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        var adminToken = await LoginAsync(
            anonymous,
            ReviewServiceApiFactory.AdminEmail,
            ReviewServiceApiFactory.AdminPassword);
        var reviewerToken = await LoginAsync(anonymous, ReviewerEmail, ReviewerPassword);

        using var admin = factory.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var categoryResponse = await admin.PostAsJsonAsync("/categories", new { name = "Movies" });
        categoryResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryViewModel>();

        var itemResponse = await admin.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            description = "Paul Atreides travels to Arrakis to reclaim his family's name.",
            releaseDate = "2021-10-22T00:00:00+00:00",
            categoryId = category!.Id
        });
        itemResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await itemResponse.Content.ReadFromJsonAsync<ItemViewModel>();

        reviewer.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", reviewerToken);

        var reviewResponse = await reviewer.PostAsJsonAsync("/reviews", new
        {
            title = "Still holds up",
            review = "A patient science-fiction epic that earns every minute.",
            rating = 5,
            itemId = item!.Id
        });
        reviewResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var review = await reviewResponse.Content.ReadFromJsonAsync<ReviewViewModel>();

        // Browsing and reading reviews stay public.
        var items = await anonymous.GetFromJsonAsync<List<ItemViewModel>>("/items?pageIndex=1&pageSize=10");
        items.Should().ContainSingle(q => q.Id == item.Id)
            .Which.CategoryName.Should().Be("Movies");

        var reviews = await anonymous.GetFromJsonAsync<List<ReviewViewModel>>($"/items/{item.Id}/reviews");
        reviews.Should().ContainSingle();
        var storedReview = reviews!.Single();
        // Postgres stores timestamps at microsecond precision, so the round-trip
        // can shave the sub-microsecond ticks off the in-memory value.
        storedReview.Should().BeEquivalentTo(
            review!,
            options => options.Excluding(q => q.CreatedAt)
                .Excluding(q => q.Username)
                .Excluding(q => q.UserImageUrl));
        storedReview.CreatedAt.Should().BeCloseTo(review!.CreatedAt, TimeSpan.FromMilliseconds(1));
        storedReview.Username.Should().Be(ReviewerUsername);
        storedReview.UserImageUrl.Should().BeNull();
        storedReview.IsDeleted.Should().BeFalse();

        // Authorship comes from the token, not from the request body.
        var reviewerId = await FindUserIdAsync(factory, ReviewerUsername);
        review!.UserId.Should().Be(reviewerId);
    }

    [Fact]
    public async Task RegisterThenLogin_ShouldStoreABcryptHashAndAuthenticate()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        using (var scope = factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
            var user = await context.Users
                .AsNoTracking()
                .SingleAsync(q => q.Username == ReviewerUsername);
            user.PasswordHash.Should().StartWith("$2");
        }

        var token = await LoginAsync(client, ReviewerEmail, ReviewerPassword);

        token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Register_AfterTheRequestLimit_ShouldReturnTooManyRequestsWithRetryAfter()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, permitLimit: 1);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = "rate-limit-one@integration.test"
        });
        var second = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = "rate-limit-two@integration.test"
        });

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        second.Headers.RetryAfter.Should().NotBeNull();
        second.Headers.RetryAfter!.Delta.Should().BePositive();
    }

    [Fact]
    public async Task LoginWithEmailAddress_ShouldAuthenticate()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        // The address is stored in lower case, so a mixed-case sign-in still works.
        var token = await LoginAsync(client, ReviewerEmail.ToUpperInvariant(), ReviewerPassword);
        token.Should().NotBeNullOrWhiteSpace();

        var wrongPassword = await client.PostAsJsonAsync("/users/login", new
        {
            email = ReviewerEmail,
            password = "NotThePassword1!"
        });
        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LoginWithUsername_ShouldNoLongerAuthenticate()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        var response = await client.PostAsJsonAsync("/users/login", new
        {
            email = ReviewerUsername,
            password = ReviewerPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateItem_AsRegularUser_ShouldReturnForbidden()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = ReviewerPassword,
            email = ReviewerEmail
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(ReviewerEmail);

        var token = await LoginAsync(client, ReviewerEmail, ReviewerPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/items", new
        {
            name = "Dune",
            categoryId = 1
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/users/login", new { email, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var tokens = await response.Content.ReadFromJsonAsync<LoginResponse>();

        return tokens!.AccessToken;
    }

    private static async Task<long> FindUserIdAsync(ReviewServiceApiFactory factory, string username)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var user = await users.FindByUsernameAsync(username, CancellationToken.None);

        return user!.Id;
    }

    // The login response keeps the snake_case field names of the token pair.
    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
