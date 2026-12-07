using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Domain.Exceptions;
using ReviewService.Infrastructure;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Drives the e-mail activation flow through the real pipeline: registration
/// records the activation mail instead of sending it, the token travels back
/// out of the link, and the assertions cover the public contract — the sign-in
/// refuses an unconfirmed account, one token works once, an expired, used or
/// unknown token answers with one message, and resending invalidates the
/// previous link.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class EmailVerificationEndpointTests
{
    private const string Email = "verify-user@integration.test";

    private const string Password = "Original123!";

    private static readonly Regex TokenPattern = new(
        "verify-email\\?token=(?<token>[A-Za-z0-9_-]+)",
        RegexOptions.Compiled);

    private readonly PostgresFixture _postgresFixture;

    public EmailVerificationEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task Register_ShouldMailAnActivationLinkAndRefuseSignInUntilItIsUsed()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var mail = factory.RecordedEmails.Messages.Should().ContainSingle().Subject;
        mail.To.Should().Be(Email);
        mail.Subject.Should().Be(EmailVerificationMail.Subject);
        mail.HtmlBody.Should()
            .Contain($"{ReviewServiceApiFactory.FrontendBaseUrl}/verify-email?token=");

        var refused = await LoginAsync(client, Email, Password, HttpStatusCode.Forbidden);
        (await refused.Content.ReadFromJsonAsync<ProblemDetailsResponse>())!
            .Detail.Should().Be(EmailNotConfirmedException.DefaultMessage);

        var verification = await client.PostAsJsonAsync("/auth/verify-email", new
        {
            token = ExtractToken(mail)
        });
        verification.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await LoginAsync(client, Email, Password, HttpStatusCode.OK);
    }

    [Fact]
    public async Task VerifyEmail_WithTheSameTokenTwice_ShouldRejectTheSecondUse()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = ExtractToken(factory.RecordedEmails.Messages.Single());

        var first = await client.PostAsJsonAsync("/auth/verify-email", new { token });
        var second = await client.PostAsJsonAsync("/auth/verify-email", new { token });

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await AssertInvalidTokenAsync(second);
        await LoginAsync(client, Email, Password, HttpStatusCode.OK);
    }

    [Fact]
    public async Task VerifyEmail_WithAnUnknownToken_ShouldAnswerTheSameError()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var response = await client.PostAsJsonAsync("/auth/verify-email", new
        {
            token = "not-a-token-that-was-ever-issued"
        });

        await AssertInvalidTokenAsync(response);
        await LoginAsync(client, Email, Password, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task VerifyEmail_WithAnExpiredToken_ShouldAnswerTheSameError()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var token = ExtractToken(factory.RecordedEmails.Messages.Single());
        await ExpireTokensAsync(factory);

        var response = await client.PostAsJsonAsync("/auth/verify-email", new { token });

        await AssertInvalidTokenAsync(response);
        await LoginAsync(client, Email, Password, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ResendVerification_ShouldIssueANewLinkAndInvalidateTheOldOne()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);
        var firstToken = ExtractToken(factory.RecordedEmails.Messages.Single());

        var resent = await ResendAsync(client, factory, Email);
        resent.StatusCode.Should().Be(HttpStatusCode.OK);
        (await resent.Content.ReadAsStringAsync())
            .Should().Contain(ResendEmailVerificationHandler.ResponseMessage);

        factory.RecordedEmails.Messages.Should().HaveCount(2);
        var secondToken = ExtractToken(factory.RecordedEmails.Messages[1]);
        secondToken.Should().NotBe(firstToken);

        var old = await client.PostAsJsonAsync("/auth/verify-email", new { token = firstToken });
        await AssertInvalidTokenAsync(old);

        var current = await client.PostAsJsonAsync("/auth/verify-email", new { token = secondToken });
        current.StatusCode.Should().Be(HttpStatusCode.NoContent);

        await LoginAsync(client, Email, Password, HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResendVerification_WithAnUnknownEmail_ShouldAnswerTheSameAndSendNothing()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var known = await ResendAsync(client, factory, Email);
        var unknown = await ResendAsync(client, factory, "nobody@integration.test");

        unknown.StatusCode.Should().Be(known.StatusCode);
        unknown.StatusCode.Should().Be(HttpStatusCode.OK);

        var knownBody = await known.Content.ReadAsStringAsync();
        var unknownBody = await unknown.Content.ReadAsStringAsync();
        unknownBody.Should().Be(knownBody);
        unknownBody.Should().Contain(ResendEmailVerificationHandler.ResponseMessage);

        // The registration mail plus the one resend for the known address.
        factory.RecordedEmails.Messages.Should().HaveCount(2);
        factory.RecordedEmails.Messages.Should().OnlyContain(mail => mail.To == Email);
    }

    [Fact]
    public async Task ResendVerification_AfterTheHourlyBudget_ShouldSendNothingForTheSameAddress()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, verificationHourlyLimit: 1);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var first = await ResendAsync(client, factory, Email);
        var second = await ResendAsync(client, factory, Email);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);

        // The registration mail already spent the one allowed mail for the hour.
        factory.RecordedEmails.Messages.Should().ContainSingle();
    }

    [Fact]
    public async Task VerifyEmail_AfterTheRequestLimit_ShouldReturnTooManyRequestsWithoutSpendingTheResendBudget()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, permitLimit: 2);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var first = await client.PostAsJsonAsync("/auth/verify-email", new { token = "any-token" });
        var second = await client.PostAsJsonAsync("/auth/verify-email", new { token = "any-token" });
        var third = await client.PostAsJsonAsync("/auth/verify-email", new { token = "any-token" });

        first.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        second.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.RetryAfter.Should().NotBeNull();
        third.Headers.RetryAfter!.Delta.Should().BePositive();

        // Verification and resending have separate windows: burning the
        // attempts on a stale link must not also lock out the replacement.
        var resend = await client.PostAsJsonAsync("/auth/resend-verification", new { email = Email });
        resend.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResendVerification_AfterTheRequestLimit_ShouldReturnTooManyRequests()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture, permitLimit: 2);
        await factory.InitializeDatabaseAsync();
        using var client = await RegisterAsync(factory);

        var first = await ResendAsync(client, factory, Email);
        var second = await ResendAsync(client, factory, Email);
        var third = await ResendAsync(client, factory, Email);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.RetryAfter.Should().NotBeNull();
        third.Headers.RetryAfter!.Delta.Should().BePositive();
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

        return client;
    }

    private static async Task<HttpResponseMessage> ResendAsync(
        HttpClient client,
        ReviewServiceApiFactory factory,
        string email)
    {
        var response = await client.PostAsJsonAsync("/auth/resend-verification", new { email });
        await factory.WaitForEmailVerificationRequestsAsync();
        return response;
    }

    private static string ExtractToken(EmailMessage mail)
    {
        var match = TokenPattern.Match(mail.HtmlBody);
        match.Success.Should().BeTrue("the activation mail has to carry a usable link");
        return match.Groups["token"].Value;
    }

    private static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password,
        HttpStatusCode expected)
    {
        var response = await client.PostAsJsonAsync("/users/login", new { email, password });
        response.StatusCode.Should().Be(expected);

        return response;
    }

    private static async Task ExpireTokensAsync(ReviewServiceApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        var expiredAt = DateTime.SpecifyKind(
            TimeProvider.System.GetUtcNow().UtcDateTime.AddMinutes(-1),
            DateTimeKind.Unspecified);

        await context.EmailVerificationTokens.ExecuteUpdateAsync(
            setters => setters.SetProperty(
                token => token.ExpiresAt,
                expiredAt));
    }

    private static async Task AssertInvalidTokenAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>();
        problem!.Detail.Should().Be(InvalidEmailVerificationTokenException.DefaultMessage);
    }

    private sealed record ProblemDetailsResponse(
        [property: JsonPropertyName("detail")] string? Detail);
}
