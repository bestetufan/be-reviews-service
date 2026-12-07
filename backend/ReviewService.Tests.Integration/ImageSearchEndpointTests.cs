using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the administrator-only image search over HTTP. The provider is not
/// reached: the test host starts in the <c>Testing</c> environment without a
/// TMDB key, so a supported category answers 503 while the rules around it
/// (authorization, category lookup, validation) stay observable.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class ImageSearchEndpointTests
{
    private const string ReviewerUsername = "image-reviewer";

    private const string ReviewerPassword = "Reviewer123!";

    private const string ReviewerEmail = "image-reviewer@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public ImageSearchEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task SearchImages_WithoutAToken_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/admin/image-search?categoryId=1&q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SearchImages_AsANonAdmin_ShouldReturnForbidden()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var reviewer = await CreateReviewerClientAsync(factory);

        var response = await reviewer.GetAsync("/admin/image-search?categoryId=1&q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SearchImages_WithAnUnknownCategory_ShouldReturnNotFound()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.GetAsync("/admin/image-search?categoryId=999999&q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SearchImages_WithACategoryWithoutProvider_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "POIs");

        var response = await admin.GetAsync($"/admin/image-search?categoryId={categoryId}&q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SearchImages_WithATermThatIsTooShort_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.GetAsync("/admin/image-search?categoryId=1&q=a");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SearchImages_WithoutAConfiguredKey_ShouldReturnServiceUnavailable()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);
        var categoryId = await CreateCategoryAsync(admin, "Movies");

        var response = await admin.GetAsync($"/admin/image-search?categoryId={categoryId}&q=dune");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>();
        problem!.Detail.Should().Be(ImageSearchUnavailableException.NotConfiguredMessage);
    }

    [Fact]
    public async Task ListCategories_WithoutAToken_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/admin/image-search/categories");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListCategories_AsAnAdmin_ShouldReportEveryProviderCategory()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var admin = await CreateAdminClientAsync(factory);

        var response = await admin.GetAsync("/admin/image-search/categories");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await response.Content.ReadFromJsonAsync<string[]>();

        // The list comes from the provider registrations: TMDB covers movies and
        // series, AniList covers anime, Hardcover covers books, IGDB covers
        // games, and a category such as POIs stays out.
        categories.Should().Contain("Movies").And.Contain("Series").And.Contain("Anime")
            .And.Contain("Books").And.Contain("Games");
        categories.Should().NotContain("POIs");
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

    // ProblemDetails keeps the lower-case field names of the JSON body.
    private sealed record ProblemBody([property: JsonPropertyName("detail")] string? Detail);

    // The login response keeps the snake_case field names of the token pair.
    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
