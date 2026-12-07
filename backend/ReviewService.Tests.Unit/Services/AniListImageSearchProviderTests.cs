using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Infrastructure.Images;

namespace ReviewService.Tests.Unit.Services;

public class AniListImageSearchProviderTests
{
    [Fact]
    public async Task SearchAsync_ForAnime_ShouldMapTitleYearAndCover()
    {
        var handler = StubHandler.Json("""
            {
              "data": {
                "Page": {
                  "media": [
                    {
                      "id": 1,
                      "title": { "romaji": "Cowboy Bebop", "english": "Cowboy Bebop", "native": "カウボーイビバップ" },
                      "startDate": { "year": 1998 },
                      "coverImage": {
                        "extraLarge": "https://s4.anilist.co/file/anilistcdn/media/anime/cover/large/bx1.png",
                        "large": "https://s4.anilist.co/file/anilistcdn/media/anime/cover/medium/bx1.png"
                      }
                    },
                    {
                      "id": 5,
                      "title": { "romaji": "Cowboy Bebop: Tengoku no Tobira", "english": null, "native": null },
                      "startDate": { "year": 2001 },
                      "coverImage": { "extraLarge": null, "large": "https://s4.anilist.co/file/anilistcdn/media/anime/cover/medium/bx5.jpg" }
                    }
                  ]
                }
              }
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Anime", "cowboy bebop", 10, CancellationToken.None);

        candidates.Should().HaveCount(2);
        var first = candidates.First();
        first.Title.Should().Be("Cowboy Bebop");
        first.Year.Should().Be(1998);
        first.ImageUrl.Should().Be("https://s4.anilist.co/file/anilistcdn/media/anime/cover/large/bx1.png");
        first.SourceName.Should().Be("AniList");
        first.ExternalId.Should().Be("1");

        // The English title is missing on the second entry, so the romaji name
        // is the fallback; a missing extra-large cover falls back to large.
        var second = candidates.Last();
        second.Title.Should().Be("Cowboy Bebop: Tengoku no Tobira");
        second.Year.Should().Be(2001);
        second.ImageUrl.Should().Be("https://s4.anilist.co/file/anilistcdn/media/anime/cover/medium/bx5.jpg");
    }

    [Fact]
    public async Task SearchAsync_ShouldDropEntriesWithoutCoverOrTitleAndRespectTheLimit()
    {
        var handler = StubHandler.Json("""
            {
              "data": {
                "Page": {
                  "media": [
                    {
                      "id": 1,
                      "title": { "romaji": "No cover" },
                      "startDate": { "year": 2000 },
                      "coverImage": { "extraLarge": null, "large": null }
                    },
                    {
                      "id": 2,
                      "title": { "romaji": "First" },
                      "startDate": { "year": 2001 },
                      "coverImage": { "large": "https://s4.anilist.co/a.jpg" }
                    },
                    {
                      "id": 3,
                      "title": { "romaji": "Second" },
                      "startDate": { "year": 2002 },
                      "coverImage": { "large": "https://s4.anilist.co/b.jpg" }
                    },
                    {
                      "id": 4,
                      "title": { "romaji": "Third" },
                      "startDate": { "year": 2003 },
                      "coverImage": { "large": "https://s4.anilist.co/c.jpg" }
                    },
                    {
                      "id": 5,
                      "title": { "romaji": null, "english": null, "native": null },
                      "startDate": { "year": 2004 },
                      "coverImage": { "large": "https://s4.anilist.co/d.jpg" }
                    }
                  ]
                }
              }
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Anime", "anime", 2, CancellationToken.None);

        candidates.Select(candidate => candidate.Title).Should().Equal("First", "Second");
    }

    [Fact]
    public async Task SearchAsync_WithoutAStartDate_ShouldLeaveTheYearEmpty()
    {
        var handler = StubHandler.Json("""
            {
              "data": {
                "Page": {
                  "media": [
                    {
                      "id": 1,
                      "title": { "romaji": "Announced" },
                      "startDate": { "year": null },
                      "coverImage": { "large": "https://s4.anilist.co/a.jpg" }
                    }
                  ]
                }
              }
            }
            """);
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Anime", "announced", 10, CancellationToken.None);

        candidates.Single().Year.Should().BeNull();
    }

    [Fact]
    public async Task SearchAsync_ShouldPostTheGraphQlQueryWithTheSearchTermInTheBodyOnly()
    {
        var handler = StubHandler.Json("""{ "data": { "Page": { "media": [] } } }""");
        var sut = CreateProvider(handler);

        await sut.SearchAsync("Anime", "cowboy bebop", 10, CancellationToken.None);

        handler.Requests.Should().ContainSingle();
        var request = handler.Requests.Single();
        request.Method.Should().Be(HttpMethod.Post);
        request.Uri.Should().Be(AniListImageSearchProvider.BaseUrl);
        request.Body.Should().Contain("\"search\":\"cowboy bebop\"");
        request.Body.Should().Contain("coverImage");
        request.Uri.Should().NotContain("cowboy");
    }

    [Fact]
    public async Task SearchAsync_WhenTheRateLimitIsHit_ShouldReportAFixedSentence()
    {
        var handler = StubHandler.Status(
            HttpStatusCode.TooManyRequests,
            """{ "data": null, "errors": [ { "message": "Too Many Requests.", "status": 429 } ] }""");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Anime", "cowboy bebop", 10, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<ImageSearchUnavailableException>()).Which;
        exception.Message.Should().Be(ImageSearchUnavailableException.ProviderFailedMessage);
        exception.Message.Should().NotContain("Too Many Requests");
    }

    [Fact]
    public async Task SearchAsync_WithAGraphQlError_ShouldReportAFailure()
    {
        var handler = StubHandler.Json(
            """{ "data": null, "errors": [ { "message": "Invalid search", "status": 400 } ] }""");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Anime", "cowboy bebop", 10, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
    }

    [Fact]
    public async Task SearchAsync_WhenTheRequestFails_ShouldNotLogTheRequestUrlOrTheSearchTerm()
    {
        const string requestUrl = AniListImageSearchProvider.BaseUrl;
        var logger = new CapturingLogger<AniListImageSearchProvider>();
        var handler = StubHandler.Failure(
            new HttpRequestException($"Failed to reach {requestUrl}?search=cowboy-bebop"));
        var sut = CreateProvider(handler, logger);

        Func<Task> action = () => sut.SearchAsync("Anime", "cowboy-bebop", 10, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(requestUrl, StringComparison.Ordinal) ||
            entry.Contains("cowboy-bebop", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchAsync_WithZeroLimit_ShouldReturnNothingWithoutCallingTheProvider()
    {
        var handler = StubHandler.Json("""{ "data": { "Page": { "media": [] } } }""");
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Anime", "cowboy bebop", 0, CancellationToken.None);

        candidates.Should().BeEmpty();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchAsync_ForAnotherCategory_ShouldReturnNothingWithoutCallingTheProvider()
    {
        var handler = StubHandler.Json("""{ "data": { "Page": { "media": [] } } }""");
        var sut = CreateProvider(handler);

        var candidates = await sut.SearchAsync("Movies", "dune", 10, CancellationToken.None);

        candidates.Should().BeEmpty();
        handler.Requests.Should().BeEmpty();
    }

    [Fact]
    public void SearchAsync_ShouldClaimOnlyTheAnimeCategory()
    {
        var sut = CreateProvider(StubHandler.Json("{}"));

        sut.SupportedCategories.Should().BeEquivalentTo("Anime");
        sut.SourceName.Should().Be("AniList");
    }

    private static AniListImageSearchProvider CreateProvider(
        StubHandler handler,
        ILogger<AniListImageSearchProvider>? logger = null)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(AniListImageSearchProvider.BaseUrl) };

        return new AniListImageSearchProvider(
            client,
            logger ?? Mock.Of<ILogger<AniListImageSearchProvider>>());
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

        public List<RecordedRequest> Requests { get; } = [];

        public static StubHandler Json(string body) =>
            new(HttpStatusCode.OK, body, "application/json");

        public static StubHandler Status(HttpStatusCode statusCode, string body) =>
            new(statusCode, body, "application/json");

        public static StubHandler Failure(Exception exception) =>
            new(HttpStatusCode.OK, string.Empty, "application/json", exception);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var body = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            Requests.Add(new RecordedRequest(request.Method, request.RequestUri!.ToString(), body));

            if (_exception is not null)
            {
                throw _exception;
            }

            return new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_body, Encoding.UTF8, _contentType)
            };
        }

        public sealed record RecordedRequest(HttpMethod Method, string Uri, string Body);
    }
}
