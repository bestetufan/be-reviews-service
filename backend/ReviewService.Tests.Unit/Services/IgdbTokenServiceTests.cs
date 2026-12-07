using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class IgdbTokenServiceTests
{
    private const string ClientId = "test-client-id";
    private const string ClientSecret = "test-client-secret";

    [Fact]
    public async Task GetAccessTokenAsync_ShouldRequestOnceAndReuseTheCachedToken()
    {
        var handler = IgdbStubHandler.Json(TokenJson("access-1", 3600));
        var sut = CreateService(handler);

        var first = await sut.GetAccessTokenAsync(CancellationToken.None);
        var second = await sut.GetAccessTokenAsync(CancellationToken.None);

        first.Should().Be("access-1");
        second.Should().Be("access-1");
        handler.CallCount.Should().Be(1);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.Should().EndWith("/oauth2/token");
        request.Uri.Should().NotContain("client_id");
        request.Body.Should().Contain("client_id=test-client-id");
        request.Body.Should().Contain("client_secret=test-client-secret");
        request.Body.Should().Contain("grant_type=client_credentials");
    }

    [Fact]
    public async Task GetAccessTokenAsync_ShouldRefreshSixtySecondsBeforeExpiry()
    {
        var time = new TestTimeProvider();
        var handler = IgdbStubHandler.Json(TokenJson("access-1", 120));
        var sut = CreateService(handler, timeProvider: time);

        await sut.GetAccessTokenAsync(CancellationToken.None);
        time.Advance(TimeSpan.FromSeconds(59));
        await sut.GetAccessTokenAsync(CancellationToken.None);

        handler.CallCount.Should().Be(1);

        time.Advance(TimeSpan.FromSeconds(2));
        await sut.GetAccessTokenAsync(CancellationToken.None);

        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task GetAccessTokenAsync_WithConcurrentCallers_ShouldRequestOneToken()
    {
        var handler = new IgdbStubHandler((_, _) => IgdbStubHandler.JsonResponse(TokenJson("access-1", 3600)))
        {
            Delay = TimeSpan.FromMilliseconds(100)
        };
        var sut = CreateService(handler);

        var tokens = await Task.WhenAll(
            Enumerable.Range(0, 10)
                .Select(_ => sut.GetAccessTokenAsync(CancellationToken.None)));

        tokens.Should().OnlyContain(token => token == "access-1");
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task GetAccessTokenAsync_WhenTheBodyFormIsRejected_ShouldRetryOnceWithTheQueryString()
    {
        var logger = new CapturingLogger<IgdbTokenService>();
        var handler = new IgdbStubHandler((request, _) =>
        {
            if (request.RequestUri!.Query.Length == 0)
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent(
                        "Bad request for client test-client-id and test-client-secret",
                        Encoding.UTF8,
                        "text/plain")
                };
            }

            return IgdbStubHandler.JsonResponse(TokenJson("access-query", 3600));
        });
        var sut = CreateService(handler, logger);

        var token = await sut.GetAccessTokenAsync(CancellationToken.None);

        token.Should().Be("access-query");
        handler.CallCount.Should().Be(2);

        var queryRequest = handler.Requests[1];
        queryRequest.Uri.Should().Contain("client_id=test-client-id");
        queryRequest.Uri.Should().Contain("client_secret=test-client-secret");
        queryRequest.Uri.Should().Contain("grant_type=client_credentials");
        queryRequest.Body.Should().BeNull();

        // The fallback URL carries the secrets; neither it nor the body may
        // reach the log.
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(ClientId, StringComparison.Ordinal) ||
            entry.Contains(ClientSecret, StringComparison.Ordinal) ||
            entry.Contains("id.twitch.tv", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetAccessTokenAsync_WhenTheRequestFails_ShouldNotLogTheSecretOrUrl()
    {
        const string url = "https://id.twitch.tv/oauth2/token?client_secret=test-client-secret";
        var logger = new CapturingLogger<IgdbTokenService>();
        var handler = new IgdbStubHandler((_, _) =>
            throw new HttpRequestException($"Failed to reach {url}"));
        var sut = CreateService(handler, logger);

        Func<Task> action = () => sut.GetAccessTokenAsync(CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<ImageSearchUnavailableException>()).Which;
        exception.Message.Should().Be(ImageSearchUnavailableException.ProviderFailedMessage);
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(ClientId, StringComparison.Ordinal) ||
            entry.Contains(ClientSecret, StringComparison.Ordinal) ||
            entry.Contains(url, StringComparison.Ordinal) ||
            entry.Contains("id.twitch.tv", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetAccessTokenAsync_WithoutATokenInTheAnswer_ShouldReportAFixedFailure()
    {
        var handler = IgdbStubHandler.Json("""{ "expires_in": 3600 }""");
        var sut = CreateService(handler);

        Func<Task> action = () => sut.GetAccessTokenAsync(CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
    }

    private static IgdbTokenService CreateService(
        IgdbStubHandler handler,
        CapturingLogger<IgdbTokenService>? logger = null,
        TimeProvider? timeProvider = null)
    {
        var options = Options.Create(ConfiguredOptions());

        return new IgdbTokenService(
            new IgdbStubHttpClientFactory(handler, options.Value.TokenBaseUrl),
            options,
            logger ?? Mock.Of<ILogger<IgdbTokenService>>(),
            timeProvider ?? TimeProvider.System);
    }

    private static IgdbOptions ConfiguredOptions() => new()
    {
        ClientId = ClientId,
        ClientSecret = ClientSecret
    };

    private static string TokenJson(string token, int expiresIn) =>
        $$"""{ "access_token": "{{token}}", "expires_in": {{expiresIn}}, "token_type": "bearer" }""";
}
