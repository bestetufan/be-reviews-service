using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class IgdbImageSearchProviderTests
{
    private const string CoverBase = "https://images.igdb.com/igdb/image/upload/t_cover_big_2x";

    [Fact]
    public async Task SearchAsync_ForGames_ShouldMapTitlesYearsCoversAndIds()
    {
        var handler = IgdbStubHandler.Json("""
            [
              {
                "id": 1942,
                "name": "Hades",
                "first_release_date": 1592524800,
                "cover": { "image_id": "cover-hades" },
                "total_rating_count": 800,
                "version_parent": null
              },
              {
                "id": 2000,
                "name": "Hades Undated",
                "cover": { "image_id": "cover-undated" },
                "total_rating_count": 100
              },
              {
                "id": 3000,
                "name": "Hades Without Cover",
                "first_release_date": 1592524800,
                "total_rating_count": 5000
              },
              {
                "id": 4000,
                "name": "Hades Version",
                "first_release_date": 1592524800,
                "cover": { "image_id": "cover-version" },
                "total_rating_count": 5000,
                "version_parent": 1942
              }
            ]
            """);
        var sut = CreateProvider(handler);

        var candidates = (await sut.SearchAsync("Games", "Hades", 9, CancellationToken.None)).ToArray();

        candidates.Should().HaveCount(2);
        candidates[0].Title.Should().Be("Hades");
        candidates[0].Year.Should().Be(2020);
        candidates[0].ImageUrl.Should().Be($"{CoverBase}/cover-hades.jpg");
        candidates[0].SourceName.Should().Be("IGDB");
        candidates[0].ExternalId.Should().Be("1942");
        candidates[1].Title.Should().Be("Hades Undated");
        candidates[1].Year.Should().BeNull();
    }

    [Fact]
    public async Task SearchAsync_ShouldMatchTheQueryOnWordBoundaries()
    {
        var handler = IgdbStubHandler.Json("""
            [
              { "id": 1, "name": "Hades", "cover": { "image_id": "a" }, "total_rating_count": 10 },
              { "id": 2, "name": "Hadestown", "cover": { "image_id": "b" }, "total_rating_count": 100 },
              { "id": 3, "name": "Hades II", "cover": { "image_id": "c" }, "total_rating_count": 50 }
            ]
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        candidates.Select(candidate => candidate.Title).Should().Equal("Hades II", "Hades");
    }

    [Fact]
    public async Task SearchAsync_ShouldSortByRatingDeduplicateCoversAndTakeAtMostNine()
    {
        var games = Enumerable.Range(1, 12)
            .Select(index => new
            {
                id = index,
                name = $"Hades {index}",
                first_release_date = 1592524800,
                cover = new { image_id = index == 12 ? "cover-5" : $"cover-{index}" },
                total_rating_count = index
            });

        var handler = IgdbStubHandler.Json(JsonSerializer.Serialize(games));
        var sut = CreateProvider(handler);

        var candidates = (await sut.SearchAsync("Games", "Hades", 50, CancellationToken.None)).ToArray();

        candidates.Should().HaveCount(9);
        candidates.Select(candidate => candidate.Title).Should().Equal(
            "Hades 12",
            "Hades 11",
            "Hades 10",
            "Hades 9",
            "Hades 8",
            "Hades 7",
            "Hades 6",
            "Hades 4",
            "Hades 3");
        candidates.Select(candidate => candidate.ImageUrl).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task SearchAsync_ShouldSendTheApicalypseBodyWithEscapedQuotesAndBackslashes()
    {
        var handler = IgdbStubHandler.Json("[]");
        var sut = CreateProvider(handler);

        await sut.SearchAsync("Games", "say \"hi\" \\ there", 9, CancellationToken.None);

        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.Should().Be("https://api.igdb.com/v4/games");
        request.ClientId.Should().Be("test-client-id");
        request.Authorization.Should().Be("Bearer test-token");
        request.Body.Should().Contain("search \"say \\\"hi\\\" \\\\ there\";");
        request.Body.Should().Contain("fields name,first_release_date,cover.image_id,total_rating_count,version_parent;");
        request.Body.Should().Contain("where cover != null;");
        request.Body.Should().Contain("limit 20;");
    }

    [Fact]
    public async Task SearchAsync_WhenTheTokenIsRejected_ShouldRefreshOnceAndRetryOnce()
    {
        var tokenHandler = new IgdbStubHandler((_, index) =>
            IgdbStubHandler.JsonResponse(
                TokenJson(index == 0 ? "token-1" : "token-2")));
        var searchHandler = new IgdbStubHandler((_, index) =>
            index == 0
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                : IgdbStubHandler.JsonResponse("[]"));
        var sut = CreateProvider(searchHandler, tokenHandler);

        await sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        tokenHandler.CallCount.Should().Be(2);
        searchHandler.CallCount.Should().Be(2);
        searchHandler.Requests.Select(request => request.Authorization)
            .Should().Equal("Bearer token-1", "Bearer token-2");
    }

    [Fact]
    public async Task SearchAsync_WhenTheTokenIsStillRejectedAfterARefresh_ShouldReportAFixedFailure()
    {
        var tokenHandler = new IgdbStubHandler((_, index) =>
            IgdbStubHandler.JsonResponse(
                TokenJson(index == 0 ? "token-1" : "token-2")));
        var searchHandler = IgdbStubHandler.Status(HttpStatusCode.Unauthorized);
        var sut = CreateProvider(searchHandler, tokenHandler);

        Func<Task> action = () => sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
        tokenHandler.CallCount.Should().Be(2);
        searchHandler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task SearchAsync_WhenIGDBRateLimits_ShouldReportAFixedSentence()
    {
        var handler = IgdbStubHandler.Status(
            HttpStatusCode.TooManyRequests,
            """{ "message": "Too many requests for test-client-id" }""");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<ImageSearchUnavailableException>()).Which;
        exception.Message.Should().Be(ImageSearchUnavailableException.ProviderFailedMessage);
        exception.Message.Should().NotContain("test-client-id");
    }

    [Fact]
    public async Task SearchAsync_WhenTheRequestFails_ShouldNotLogTheUrlClientIdTokenOrBody()
    {
        const string clientId = "test-client-id";
        const string token = "test-token";
        const string body = "search \"Hades\"; fields name;";
        const string url = "https://api.igdb.com/v4/games";
        var logger = new CapturingLogger<IgdbImageSearchProvider>();
        var handler = new IgdbStubHandler((_, _) =>
            throw new HttpRequestException(
                $"Failed {url} with Client-ID {clientId}, Bearer {token}, body {body}"));
        var sut = CreateProvider(handler, logger: logger);

        Func<Task> action = () => sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(url, StringComparison.Ordinal) ||
            entry.Contains(clientId, StringComparison.Ordinal) ||
            entry.Contains(token, StringComparison.Ordinal) ||
            entry.Contains(body, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchAsync_WithoutCredentials_ShouldReportUnconfiguredAndSkipTheHttpCall()
    {
        var handler = IgdbStubHandler.Json("[]");
        var sut = CreateProvider(handler, options: new IgdbOptions());

        Func<Task> action = () => sut.SearchAsync("Games", "Hades", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.NotConfiguredMessage);
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SearchAsync_ForAnotherCategory_ShouldReturnNothingWithoutCallingTheProvider()
    {
        var handler = IgdbStubHandler.Json("[]");
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "Hades", 9, CancellationToken.None);

        candidates.Should().BeEmpty();
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SearchAsync_WithZeroLimit_ShouldReturnNothingWithoutCallingTheProvider()
    {
        var handler = IgdbStubHandler.Json("[]");
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Games", "Hades", 0, CancellationToken.None);

        candidates.Should().BeEmpty();
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public void Provider_ShouldClaimOnlyTheGamesCategory()
    {
        var sut = CreateProvider(IgdbStubHandler.Json("[]"));

        sut.SupportedCategories.Should().BeEquivalentTo("Games");
        sut.SourceName.Should().Be("IGDB");
    }

    [Fact]
    public async Task SearchAsync_WithTenConcurrentCalls_ShouldKeepAtMostFourIGDBRequestsOpen()
    {
        // The limiter measures its rate window on the injected clock. Reading a
        // FakeTimeProvider with AutoAdvanceAmount moves it one second forward,
        // which is exactly one rate-limit window, so the test can let the
        // pending calls through without real one-second sleeps. The
        // three-starts-per-second rule itself is asserted by
        // Limiter_ShouldStartAtMostThreeRequestsInAnySecond; this test only
        // pins the four-requests-in-flight ceiling. The short handler delay
        // replaces the real 1.1 s wait that used to dominate the suite.
        var time = new FakeTimeProvider { AutoAdvanceAmount = TimeSpan.FromSeconds(1) };
        using var limiter = new IgdbRequestLimiter(time);
        var handler = new IgdbStubHandler((_, _) => IgdbStubHandler.JsonResponse("[]"))
        {
            Delay = TimeSpan.FromMilliseconds(100)
        };
        var sut = CreateProvider(handler, limiter: limiter);

        var searches = Enumerable.Range(0, 10)
            .Select(_ => sut.SearchAsync("Games", "Hades", 9, CancellationToken.None))
            .ToArray();
        var all = Task.WhenAll(searches);

        // AutoAdvance only moves the clock when it is read, so keep reading it
        // while the rate-window timers are pending. The 100 ms handler delay
        // gives the four in-flight requests time to overlap.
        for (var attempt = 0; attempt < 200 && !all.IsCompleted; attempt++)
        {
            _ = time.GetUtcNow();
            await Task.Delay(10);
        }

        await all;

        handler.CallCount.Should().Be(10);
        handler.MaxConcurrency.Should().BeLessThanOrEqualTo(IgdbRequestLimiter.MaxConcurrentRequests);
        handler.MaxConcurrency.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task Limiter_ShouldStartAtMostThreeRequestsInAnySecond()
    {
        // The limiter's window runs on the injected clock, so the test moves a
        // fake clock instead of waiting on the real one. A real clock made the
        // assertion flaky: a timer that woke a few milliseconds early put a
        // fourth start inside the measured second.
        var time = new FakeTimeProvider();
        using var limiter = new IgdbRequestLimiter(time);
        var starts = new List<DateTimeOffset>();

        for (var index = 0; index < 10; index++)
        {
            var wait = limiter.WaitAsync(CancellationToken.None);

            if (!wait.IsCompleted)
            {
                // The limiter asked for a free slot in the window; move the
                // clock to the moment that slot opens and let it resume.
                time.Advance(TimeSpan.FromSeconds(1));
            }

            await wait;
            starts.Add(time.GetUtcNow());
            limiter.Release();
        }

        for (var index = 0; index < starts.Count; index++)
        {
            var inWindow = starts.Count(start =>
                start >= starts[index] &&
                start - starts[index] < TimeSpan.FromSeconds(1));

            inWindow.Should().BeLessThanOrEqualTo(IgdbRequestLimiter.MaxRequestsPerSecond);
        }

        var expected = Enumerable.Range(0, 10)
            .Select(index => TimeSpan.FromSeconds(index / IgdbRequestLimiter.MaxRequestsPerSecond))
            .ToArray();

        starts.Select(start => start - starts[0]).Should().Equal(
            expected, "three starts share a window and the fourth waits for the next one");
    }

    private static IgdbImageSearchProvider CreateProvider(
        IgdbStubHandler searchHandler,
        IgdbStubHandler? tokenHandler = null,
        IgdbOptions? options = null,
        ILogger<IgdbImageSearchProvider>? logger = null,
        IgdbRequestLimiter? limiter = null)
    {
        var resolved = options ?? ConfiguredOptions();
        var tokens = new IgdbTokenService(
            new IgdbStubHttpClientFactory(
                tokenHandler ?? IgdbStubHandler.Json(TokenJson("test-token")),
                resolved.TokenBaseUrl),
            Options.Create(resolved),
            Mock.Of<ILogger<IgdbTokenService>>(),
            TimeProvider.System);
        var client = new HttpClient(searchHandler)
        {
            BaseAddress = new Uri(resolved.BaseUrl, UriKind.Absolute)
        };

        return new IgdbImageSearchProvider(
            client,
            tokens,
            limiter ?? new IgdbRequestLimiter(TimeProvider.System),
            Options.Create(resolved),
            logger ?? Mock.Of<ILogger<IgdbImageSearchProvider>>());
    }

    private static IgdbOptions ConfiguredOptions() => new()
    {
        ClientId = "test-client-id",
        ClientSecret = "test-client-secret"
    };

    private static string TokenJson(string token) =>
        $$"""{ "access_token": "{{token}}", "expires_in": 3600, "token_type": "bearer" }""";
}
