using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;

namespace ReviewService.Tests.Integration;

[Collection(PostgreSqlCollection.Name)]
public class UsernameChangeEndpointTests
{
    private const string Password = "Secret123!";
    private const string Email = "handle-user@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public UsernameChangeEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task PatchUsername_ShouldChangeThePublicHandleAndEnforceTheCooldown()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = await SignedInClientAsync(factory);

        var response = await client.PatchAsJsonAsync("/users/me/username", new
        {
            username = "New_Handle"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<UserProfileViewModel>();
        profile!.Username.Should().Be("New_Handle");
        profile.UsernameChangedAt.Should().NotBeNull();

        using var anonymous = factory.CreateClient();
        (await anonymous.GetAsync("/users/by-username/New_Handle")).StatusCode
            .Should().Be(HttpStatusCode.OK);
        (await anonymous.GetAsync("/users/by-username/handleuser")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);

        // A second rename inside the 30-day window is a conflict, not a bad
        // request: the value itself is fine, the account simply has to wait.
        var second = await client.PatchAsJsonAsync("/users/me/username", new
        {
            username = "another_handle"
        });

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task PatchUsername_WithOnlyADifferentCase_ShouldChangeItWithoutAConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await SignedInClientAsync(factory);

        var current = UsernamePolicy.SuggestFromEmail(Email);
        var recased = current.ToUpperInvariant();

        var response = await client.PatchAsJsonAsync("/users/me/username", new
        {
            username = recased
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var profile = await response.Content.ReadFromJsonAsync<UserProfileViewModel>();
        profile!.Username.Should().Be(recased);
        profile.UsernameChangedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task PatchUsername_WithADisallowedShape_ShouldReturnBadRequest()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await SignedInClientAsync(factory);

        var response = await client.PatchAsJsonAsync("/users/me/username", new
        {
            username = "-not-allowed"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PatchUsername_WithATakenHandleInAnotherCase_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            await users.RegisterWithUsernameAsync(
                "takenname", Password, "taken@integration.test", CancellationToken.None);
        }

        using var client = await SignedInClientAsync(factory);

        var response = await client.PatchAsJsonAsync("/users/me/username", new
        {
            username = "TAKENNAME"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static async Task<HttpClient> SignedInClientAsync(ReviewServiceApiFactory factory)
    {
        var client = factory.CreateClient();

        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = Password,
            email = Email
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await factory.ConfirmEmailAsync(Email);

        var login = await client.PostAsJsonAsync("/users/login", new
        {
            email = Email,
            password = Password
        });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        return client;
    }

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
