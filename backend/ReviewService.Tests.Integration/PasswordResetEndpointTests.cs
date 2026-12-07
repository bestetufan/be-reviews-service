using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Infrastructure;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the anonymous password reset endpoints through the real pipeline: the
/// mail is recorded instead of sent, the token travels back out of the link, and
/// the assertions cover the public contract — one answer for a known and an
/// unknown address, one error for an expired, used or unknown token, and a
/// rotated security stamp that ends every session the reset did not start.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class PasswordResetEndpointTests
{
    private const string Username = "reset-user";

    private const string Email = "reset-user@integration.test";

    private const string Password = "Original123!";

    private const string NewPassword = "Replacement456!";

    private const string TooShortPassword = "short";

    private static readonly Regex TokenPattern = new(
        "reset-password\\?token=(?<token>[A-Za-z0-9_-]+)",
        RegexOptions.Compiled);

    private readonly PostgresFixture _postgresFixture;

    public PasswordResetEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task ForgotPassword_WithKnownEmail_ShouldResetThePasswordAndEndEverySession()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var previousTokens = await LoginAsync(client, Email, Password);

        var response = await RequestResetAsync(client, factory, Email);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var mail = factory.RecordedEmails.Messages.Should().ContainSingle().Subject;
        mail.To.Should().Be(Email);
        mail.HtmlBody.Should().Contain($"{ReviewServiceApiFactory.FrontendBaseUrl}/reset-password?token=");

        var reset = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token = ExtractToken(mail),
            newPassword = NewPassword
        });
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // The user signs in with the new password, and only with the new one.
        var loginFailed = await client.PostAsJsonAsync("/users/login", new
        {
            email = Email,
            password = Password
        });
        loginFailed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await LoginAsync(client, Email, NewPassword);

        // The reset rotates the security stamp, so both token types issued
        // before it stop working even though they are still cryptographically
        // valid.
        using var previousSession = factory.CreateClient();
        previousSession.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", previousTokens.AccessToken);
        var me = await previousSession.GetAsync("/users/me");
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var refresh = await client.PostAsJsonAsync("/users/refresh", new
        {
            refresh_token = previousTokens.RefreshToken
        });
        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // The password change is announced to the address on the account.
        factory.RecordedEmails.Messages.Should().HaveCount(2);
        factory.RecordedEmails.Messages[1].Subject.Should().Be("Your password was changed");
        factory.RecordedEmails.Messages[1].To.Should().Be(Email);
    }

    [Fact]
    public async Task ResetPassword_WithTheSameTokenTwice_ShouldRejectTheSecondUse()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = await RequestTokenAsync(client, factory);

        var first = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token,
            newPassword = NewPassword
        });
        var second = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token,
            newPassword = "ThirdPassword789!"
        });

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await AssertInvalidTokenAsync(second);
        await LoginAsync(client, Email, NewPassword);
    }

    [Fact]
    public async Task ResetPassword_WithAnExpiredToken_ShouldAnswerTheSameError()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = await RequestTokenAsync(client, factory);
        await ExpireTokensAsync(factory);

        var response = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token,
            newPassword = NewPassword
        });

        await AssertInvalidTokenAsync(response);
        await LoginAsync(client, Email, Password);
    }

    [Fact]
    public async Task ResetPassword_WithAnUnknownToken_ShouldAnswerTheSameError()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var response = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token = "not-a-token-that-was-ever-issued",
            newPassword = NewPassword
        });

        await AssertInvalidTokenAsync(response);
        await LoginAsync(client, Email, Password);
    }

    [Fact]
    public async Task ForgotPassword_WithAnUnknownEmail_ShouldAnswerTheSameAndSendNothing()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var known = await RequestResetAsync(client, factory, Email);
        var unknown = await RequestResetAsync(client, factory, "nobody@integration.test");

        unknown.StatusCode.Should().Be(known.StatusCode);
        unknown.StatusCode.Should().Be(HttpStatusCode.OK);

        var knownBody = await known.Content.ReadAsStringAsync();
        var unknownBody = await unknown.Content.ReadAsStringAsync();
        unknownBody.Should().Be(knownBody);
        unknownBody.Should().Contain(ForgotPasswordHandler.ResponseMessage);

        factory.RecordedEmails.Messages.Should().ContainSingle()
            .Which.To.Should().Be(Email);
    }

    [Fact]
    public async Task ForgotPassword_WithASecondRequest_ShouldInvalidateThePreviousLink()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var firstToken = await RequestTokenAsync(client, factory);
        var secondToken = await RequestTokenAsync(client, factory);

        var first = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token = firstToken,
            newPassword = "FirstAttempt789!"
        });
        await AssertInvalidTokenAsync(first);

        var second = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token = secondToken,
            newPassword = NewPassword
        });
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await LoginAsync(client, Email, NewPassword);
    }

    [Fact]
    public async Task ResetPassword_WithAPasswordBelowThePolicy_ShouldRejectItWithoutUsingTheToken()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = await RequestTokenAsync(client, factory);

        var rejected = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token,
            newPassword = TooShortPassword
        });
        rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // A refused payload never consumes the link: the user corrects the
        // password and tries again.
        var accepted = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token,
            newPassword = NewPassword
        });
        accepted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await LoginAsync(client, Email, NewPassword);
    }

    [Fact]
    public async Task ForgotPassword_AfterTheHourlyBudget_ShouldSendNothingForTheSameAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, emailHourlyLimit: 1);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var first = await RequestResetAsync(client, factory, Email);
        var second = await RequestResetAsync(client, factory, Email);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        (await second.Content.ReadAsStringAsync())
            .Should().Be(await first.Content.ReadAsStringAsync());

        factory.RecordedEmails.Messages.Should().ContainSingle();
    }

    [Fact]
    public async Task PasswordResetEndpoints_AfterTheRequestLimit_ShouldReturnTooManyRequests()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, permitLimit: 2);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var first = await RequestResetAsync(client, factory, Email);
        var second = await RequestResetAsync(client, factory, Email);
        var third = await RequestResetAsync(client, factory, Email);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        // The client learns when the window reopens, so the form can keep its
        // submit button disabled for the same period.
        third.Headers.RetryAfter.Should().NotBeNull();
        third.Headers.RetryAfter!.Delta.Should().BePositive();

        // Both anonymous endpoints share one partition per client, so a reset
        // attempt cannot be used to bypass the budget either.
        var reset = await client.PostAsJsonAsync("/auth/reset-password", new
        {
            token = "any-token",
            newPassword = NewPassword
        });
        reset.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        reset.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task ResetPassword_WithTwoConcurrentRequests_ShouldLetOnlyOneSucceed()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = await RequestTokenAsync(client, factory);

        var responses = await Task.WhenAll(
            client.PostAsJsonAsync("/auth/reset-password", new
            {
                token,
                newPassword = NewPassword
            }),
            client.PostAsJsonAsync("/auth/reset-password", new
            {
                token,
                newPassword = NewPassword
            }));

        responses.Select(response => response.StatusCode)
            .Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        factory.RecordedEmails.Messages.Should().HaveCount(2);
        await LoginAsync(client, Email, NewPassword);
    }

    private static async Task<HttpClient> RegisterAsync(ReviewServiceApiFactory factory)
    {
        var client = factory.CreateClient();
        var registration = await client.PostAsJsonAsync("/users/register", new
        {
            password = Password,
            email = Email
        });
        registration.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // The activation mail is not part of this scenario; the account is
        // confirmed directly and the recorded mail cleared, so the assertions
        // count only reset mail.
        await factory.ConfirmEmailAsync(Email);
        factory.RecordedEmails.Clear();

        return client;
    }

    private static async Task<HttpResponseMessage> RequestResetAsync(
        HttpClient client,
        ReviewServiceApiFactory factory,
        string email)
    {
        var response = await client.PostAsJsonAsync("/auth/forgot-password", new { email });
        await factory.WaitForPasswordResetRequestsAsync();
        return response;
    }

    private static async Task<string> RequestTokenAsync(
        HttpClient client,
        ReviewServiceApiFactory factory)
    {
        var response = await RequestResetAsync(client, factory, Email);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var mail = factory.RecordedEmails.Messages.Last();
        return ExtractToken(mail);
    }

    private static string ExtractToken(EmailMessage mail)
    {
        var match = TokenPattern.Match(mail.HtmlBody);
        match.Success.Should().BeTrue("the reset mail has to carry a usable link");
        return match.Groups["token"].Value;
    }

    private static async Task ExpireTokensAsync(ReviewServiceApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        var expiredAt = DateTime.SpecifyKind(
            TimeProvider.System.GetUtcNow().UtcDateTime.AddMinutes(-1),
            DateTimeKind.Unspecified);

        await context.PasswordResetTokens.ExecuteUpdateAsync(
            setters => setters.SetProperty(
                token => token.ExpiresAt,
                expiredAt));
    }

    private static async Task AssertInvalidTokenAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>();
        problem!.Detail.Should().Be(InvalidPasswordResetTokenException.DefaultMessage);
    }

    private static async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var response = await client.PostAsJsonAsync("/users/login", new { email, password });
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    private sealed record ProblemDetailsResponse(
        [property: JsonPropertyName("detail")] string? Detail);

    // The login response keeps the snake_case field names of the token pair.
    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
