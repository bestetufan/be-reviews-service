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
public class AdminUsersEndpointTests
{
    private const string Password = "Secret123!";

    private readonly PostgresFixture _postgresFixture;

    public AdminUsersEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task List_ShouldPageAndOrderAccountsByHandle()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        await SeedUserAsync(factory, "zoe", "zoe@integration.test");
        await SeedUserAsync(factory, "Bob", "bob@integration.test");
        await SeedUserAsync(factory, "alice", "alice@integration.test");

        using var admin = await CreateAdminClientAsync(factory);

        var first = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?page=1&pageSize=2");

        first.Should().NotBeNull();
        first!.TotalCount.Should().Be(4);
        first.Page.Should().Be(1);
        first.PageSize.Should().Be(2);
        first.Items.Select(q => q.Username).Should().Equal("alice", "Bob");

        var second = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?page=2&pageSize=2");

        second!.Items.Select(q => q.Username).Should().Equal("integration-admin", "zoe");
    }

    [Fact]
    public async Task List_ShouldUseTheDefaultAndTheCappedPageSize()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var admin = await CreateAdminClientAsync(factory);

        var defaults = await admin.GetFromJsonAsync<UserPageViewModel>("/admin/users");
        defaults!.Page.Should().Be(1);
        defaults.PageSize.Should().Be(GetUsersHandler.DefaultPageSize);

        var oversized = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?pageSize=500");
        oversized!.PageSize.Should().Be(GetUsersHandler.MaxPageSize);
    }

    [Fact]
    public async Task List_ShouldSearchHandleAndEmailAndHideDeletedAccounts()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        var deletedId = await SeedUserAsync(
            factory, "needle-user", "zebra@quokka.test");
        await SeedUserAsync(factory, "other", "other@integration.test");

        using var admin = await CreateAdminClientAsync(factory);

        var byEmail = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?q=ZEBRA%40QUOKKA.TEST");
        byEmail!.TotalCount.Should().Be(1);
        byEmail.Items.Should().ContainSingle().Which.Id.Should().Be(deletedId);

        var byHandle = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?q=NEEDLE-USER");
        byHandle!.TotalCount.Should().Be(1);
        byHandle.Items.Should().ContainSingle().Which.Id.Should().Be(deletedId);

        (await admin.DeleteAsync($"/users/{deletedId}")).StatusCode
            .Should().Be(HttpStatusCode.NoContent);

        // The tombstone is renamed to deleted_{id}, so a missing DeletedAt filter
        // would make this search return it.
        var tombstones = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?q=deleted");
        tombstones!.TotalCount.Should().Be(0);
        tombstones.Items.Should().BeEmpty();

        var remaining = await admin.GetFromJsonAsync<UserPageViewModel>(
            "/admin/users?pageSize=50");
        remaining!.TotalCount.Should().Be(2);
        remaining.Items.Should().NotContain(q => q.Username.StartsWith("deleted_"));
    }

    private static async Task<long> SeedUserAsync(
        ReviewServiceApiFactory factory,
        string username,
        string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var user = await users.RegisterWithUsernameAsync(
            username, Password, email, CancellationToken.None);

        return user.Id;
    }

    private static async Task<HttpClient> CreateAdminClientAsync(
        ReviewServiceApiFactory factory)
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

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
