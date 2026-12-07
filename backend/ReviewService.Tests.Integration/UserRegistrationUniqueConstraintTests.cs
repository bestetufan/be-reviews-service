using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Repositories;
using ReviewService.Application.Users;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Tests.Integration;

[Collection(PostgreSqlCollection.Name)]
public class UserRegistrationUniqueConstraintTests
{
    private const string Password = "Secret123";

    private readonly PostgresFixture _postgresFixture;

    public UserRegistrationUniqueConstraintTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task RegisterWithUsernameAsync_WhenUsernameUniqueConstraintWinsRace_ShouldNameUsername()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        factory.RegistrationRaceInterceptor.OnNextSave(ct =>
            RegisterCompetingUserAsync(factory, "same-username", "competitor@example.test", ct));

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        Func<Task> act = () => users.RegisterWithUsernameAsync(
            "same-username",
            Password,
            "request@example.test",
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<UserExistsException>();
        exception.WithMessage("This username is already taken.");
    }

    [Fact]
    public async Task RegisterAsync_WhenTheGeneratedUsernameIsTakenDuringTheSave_ShouldRetryWithASuffix()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        var generated = UsernamePolicy.SuggestFromEmail("request@example.test");

        factory.RegistrationRaceInterceptor.OnNextSave(ct =>
            RegisterCompetingUserAsync(factory, generated, "competitor@example.test", ct));

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var created = await users.RegisterAsync(
            "request@example.test",
            Password,
            CancellationToken.None);

        created.Username.Should().Be(UsernamePolicy.WithSuffix(generated, 1));
        created.Email.Should().Be("request@example.test");
    }

    [Fact]
    public async Task RegisterAsync_WhenEmailUniqueConstraintWinsRace_ShouldNameEmail()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        factory.RegistrationRaceInterceptor.OnNextSave(ct =>
            RegisterCompetingUserAsync(factory, "competitor", "same@example.test", ct));

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        Func<Task> act = () => users.RegisterAsync(
            "same@example.test",
            Password,
            CancellationToken.None);

        var exception = await act.Should().ThrowAsync<UserExistsException>();
        exception.WithMessage("This email address is already in use.");
    }

    [Fact]
    public async Task Register_WhenEmailUniqueConstraintWinsRace_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        factory.RegistrationRaceInterceptor.OnNextSave(ct =>
            RegisterCompetingUserAsync(factory, "competitor", "same@example.test", ct));

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/users/register", new
        {
            password = Password,
            email = "same@example.test"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_WithEmailCaseAndWhitespaceDifference_ShouldReturnConflict()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient();
        var first = await client.PostAsJsonAsync("/users/register", new
        {
            password = Password,
            email = " Alice@Example.test "
        });
        first.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var duplicate = await client.PostAsJsonAsync("/users/register", new
        {
            password = Password,
            email = "  alice@EXAMPLE.test  "
        });

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static async Task RegisterCompetingUserAsync(
        ReviewServiceApiFactory factory,
        string username,
        string email,
        CancellationToken cancellationToken)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        await users.RegisterWithUsernameAsync(username, Password, email, cancellationToken);
    }
}
