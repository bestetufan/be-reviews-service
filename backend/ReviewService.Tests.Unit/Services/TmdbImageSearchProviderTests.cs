using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class TmdbImageSearchProviderTests
{
    private const string BaseUrl = "https://api.themoviedb.org/3/";

    [Fact]
    public async Task SearchAsync_ForMovies_ShouldMapTitleYearAndPoster()
    {
        var handler = StubHandler.Json("""
            {
              "results": [
                {
                  "id": 693134,
                  "title": "Dune: Part Two",
                  "release_date": "2024-02-27",
                  "poster_path": "/dune-two.jpg"
                },
                {
                  "id": 438631,
                  "title": "Dune",
                  "release_date": "2021-09-15",
                  "poster_path": "/dune.jpg"
                }
              ]
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        candidates.Should().HaveCount(2);
        var first = candidates.First();
        first.Title.Should().Be("Dune: Part Two");
        first.Year.Should().Be(2024);
        first.ImageUrl.Should().Be("https://image.tmdb.org/t/p/w500/dune-two.jpg");
        first.SourceName.Should().Be("TMDB");
        first.ExternalId.Should().Be("693134");

        handler.RequestUris.Should().ContainSingle();
        handler.RequestUris[0].Should().Contain("search/movie");
        handler.RequestUris[0].Should().Contain("query=dune");
        handler.RequestUris[0].Should().Contain("api_key=test-key");
    }

    [Fact]
    public async Task SearchAsync_ForSeries_ShouldUseTheTvEndpointAndTheAirDate()
    {
        var handler = StubHandler.Json("""
            {
              "results": [
                {
                  "id": 1399,
                  "name": "Game of Thrones",
                  "first_air_date": "2011-04-17",
                  "poster_path": "/got.jpg"
                }
              ]
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Series", "game of thrones", 10, CancellationToken.None);

        candidates.Should().ContainSingle();
        candidates.Single().Title.Should().Be("Game of Thrones");
        candidates.Single().Year.Should().Be(2011);
        handler.RequestUris[0].Should().Contain("search/tv");
    }

    [Fact]
    public async Task SearchAsync_ShouldDropCandidatesWithoutPosterAndRespectTheLimit()
    {
        var handler = StubHandler.Json("""
            {
              "results": [
                { "id": 1, "title": "No poster", "release_date": "2000-01-01", "poster_path": null },
                { "id": 2, "title": "First", "release_date": "2001-01-01", "poster_path": "/a.jpg" },
                { "id": 3, "title": "Second", "release_date": "2002-01-01", "poster_path": "/b.jpg" },
                { "id": 4, "title": "Third", "release_date": "2003-01-01", "poster_path": "/c.jpg" },
                { "id": 5, "title": "No title", "release_date": "2004-01-01", "poster_path": "/d.jpg" }
              ]
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "dune", 2, CancellationToken.None);

        candidates.Select(candidate => candidate.Title).Should().Equal("First", "Second");
    }

    [Fact]
    public async Task SearchAsync_WithAnEmptyDate_ShouldLeaveTheYearEmpty()
    {
        var handler = StubHandler.Json("""
            {
              "results": [
                { "id": 1, "title": "Dune", "release_date": "", "poster_path": "/a.jpg" }
              ]
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        candidates.Single().Year.Should().BeNull();
    }

    [Fact]
    public async Task SearchAsync_WithoutAKey_ShouldReportUnconfiguredAndSkipTheHttpCall()
    {
        var handler = StubHandler.Json("""{ "results": [] }""");
        var sut = CreateProvider(handler, new TmdbOptions());

        Func<Task> action = () => sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.NotConfiguredMessage);
        handler.RequestUris.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchAsync_WhenTheProviderRejectsTheKey_ShouldReportAFixedSentence()
    {
        var handler = StubHandler.Status(HttpStatusCode.Unauthorized, "Invalid API key: abc123");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<ImageSearchUnavailableException>()).Which;
        exception.Message.Should().Be(ImageSearchUnavailableException.ProviderFailedMessage);
        exception.Message.Should().NotContain("abc123");
    }

    [Fact]
    public async Task SearchAsync_WhenTheRequestFails_ShouldNotLogTheRequestUrlOrCredential()
    {
        const string requestUrl = BaseUrl + "search/movie?query=dune&api_key=test-key";
        var logger = new CapturingLogger<TmdbImageSearchProvider>();
        var handler = StubHandler.Failure(new HttpRequestException($"Failed to reach {requestUrl}"));
        var sut = CreateProvider(handler, logger: logger);

        Func<Task> action = () => sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(requestUrl, StringComparison.Ordinal) ||
            entry.Contains("test-key", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchAsync_WithABodyThatIsNotASearchResponse_ShouldReportAFailure()
    {
        var handler = StubHandler.Text(HttpStatusCode.OK, "<html>gateway</html>");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
    }

    [Fact]
    public async Task SearchAsync_WithAReadAccessToken_ShouldSendItAsABearerHeader()
    {
        var handler = StubHandler.Json("""{ "results": [] }""");
        var sut = CreateProvider(handler, new TmdbOptions { ReadAccessToken = "token-value" });

        await sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        handler.Authorizations.Single().Should().Be(
            new AuthenticationHeaderValue("Bearer", "token-value"));
        handler.RequestUris.Single().Should().NotContain("api_key");
    }

    [Fact]
    public async Task SearchAsync_WithZeroLimit_ShouldReturnNothingWithoutCallingTheProvider()
    {
        var handler = StubHandler.Json("""{ "results": [] }""");
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "dune", 0, CancellationToken.None);

        candidates.Should().BeEmpty();
        handler.RequestUris.Should().BeEmpty();
    }

    [Fact]
    public void SearchAsync_ShouldClaimOnlyTheTwoCatalogueCategories()
    {
        var handler = StubHandler.Json("""{ "results": [] }""");
        var sut = CreateProvider(handler);

        sut.SupportedCategories.Should().BeEquivalentTo("Movies", "Series");
        sut.SourceName.Should().Be("TMDB");
    }

    private static TmdbImageSearchProvider CreateProvider(
        StubHandler handler,
        TmdbOptions? options = null,
        ILogger<TmdbImageSearchProvider>? logger = null)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(BaseUrl) };
        var resolved = options ?? new TmdbOptions { ApiKey = "test-key" };

        return new TmdbImageSearchProvider(
            client,
            Options.Create(resolved),
            logger ?? Mock.Of<ILogger<TmdbImageSearchProvider>>());
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(formatter(state, exception));
            if (exception is not null)
            {
                Entries.Add(exception.ToString());
            }
        }
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _body;
        private readonly string _contentType;
        private readonly Exception? _exception;

        private StubHandler(
            HttpStatusCode statusCode,
            string body,
            string contentType,
            Exception? exception = null)
        {
            _statusCode = statusCode;
            _body = body;
            _contentType = contentType;
            _exception = exception;
        }

        public List<string> RequestUris { get; } = [];

        public List<AuthenticationHeaderValue?> Authorizations { get; } = [];

        public static StubHandler Json(string body) =>
            new(HttpStatusCode.OK, body, "application/json");

        public static StubHandler Text(HttpStatusCode statusCode, string body) =>
            new(statusCode, body, "text/html");

        public static StubHandler Status(HttpStatusCode statusCode, string body) =>
            new(statusCode, body, "application/json");

        public static StubHandler Failure(Exception exception) =>
            new(HttpStatusCode.OK, string.Empty, "application/json", exception);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUris.Add(request.RequestUri!.ToString());
            Authorizations.Add(request.Headers.Authorization);

            if (_exception is not null)
            {
                return Task.FromException<HttpResponseMessage>(_exception);
            }

            return Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_body, Encoding.UTF8, _contentType)
            });
        }
    }
}
