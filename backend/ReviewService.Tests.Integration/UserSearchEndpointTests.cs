using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the public username search over HTTP. The account list is small by
/// design, so the endpoint is anonymous and only ever returns the public profile
/// shape.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class UserSearchEndpointTests
{
    private readonly PostgresFixture _postgresFixture;

    public UserSearchEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task SearchUsers_ShouldMatchTheUsernamePrefix()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        await RegisterAsync(client, "demo");
        await RegisterAsync(client, "demolition");
        await RegisterAsync(client, "demos");
        await RegisterAsync(client, "someone-else");

        var response = await client.GetAsync("/users/search?search=demo");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var users = await response.Content.ReadFromJsonAsync<List<PublicUserProfileViewModel>>();

        // The exact name leads; the prefix matches follow in similarity order.
        users![0].Username.Should().Be("demo");
        users.Select(user => user.Username).Should().BeEquivalentTo(
            "demo", "demolition", "demos");
    }

    [Fact]
    public async Task SearchUsers_ShouldNeverExposeTheEmailAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        await RegisterAsync(client, "demo");

        var response = await client.GetAsync("/users/search?search=demo");
        var json = await response.Content.ReadAsStringAsync();

        json.Should().Contain("demo");
        json.Should().NotContain("email").And.NotContain("@integration.test");
    }

    [Fact]
    public async Task SearchUsers_WithEmptyTerm_ShouldReturnNothing()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();

        await RegisterAsync(client, "demo");

        var response = await client.GetAsync("/users/search?search=");
        var users = await response.Content.ReadFromJsonAsync<List<PublicUserProfileViewModel>>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        users.Should().BeEmpty();
    }

    private static async Task RegisterAsync(HttpClient client, string username)
    {
        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = "Reviewer123!",
            email = $"{username}@integration.test"
        });

        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
