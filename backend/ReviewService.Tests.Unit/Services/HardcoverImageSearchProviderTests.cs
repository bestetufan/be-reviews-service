using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class HardcoverImageSearchProviderTests
{
    private const string Token = "test-hardcover-token";

    private static readonly string[] AnimalFarmEditionOrder =
    [
        "348227",
        "30525337",
        "18531343",
        "32538588",
        "31861233",
        "32237158",
        "33165891",
        "32188357",
        "32039528"
    ];

    [Fact]
    public async Task SearchAsync_ForAnimalFarm_ShouldPreferEnglishNewestEditionsAndReturnNine()
    {
        var sut = CreateProvider(Fixtures("animal-farm-search.json", "animal-farm-editions.json"));

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().HaveCount(9);
        candidates.Select(candidate => candidate.ExternalId).Should().Equal(AnimalFarmEditionOrder);
        candidates.Select(candidate => candidate.SourceName).Should().OnlyContain(name => name == "Hardcover");
        candidates[0].Title.Should().Be("Animal Farm");
        candidates[0].Year.Should().Be(2020);
        candidates[1].Year.Should().Be(2018);
        candidates[2].Year.Should().Be(1945);
        candidates.Should().OnlyContain(candidate =>
            candidate.ImageUrl.StartsWith("https://assets.hardcover.app/", StringComparison.Ordinal));
        candidates.Select(candidate => candidate.ImageUrl).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task SearchAsync_ForMartinEden_ShouldPreferEnglishNewestEdition()
    {
        var sut = CreateProvider(Fixtures("martin-eden-search.json", "martin-eden-editions.json"));

        var candidates = (await sut.SearchAsync("Books", "Martin Eden", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().HaveCount(9);
        candidates[0].ExternalId.Should().Be("1143440");
        candidates[0].Year.Should().Be(2020);
        candidates[0].Title.Should().Be("Martin Eden Annotated");
        candidates.Select(candidate => candidate.Year).Should().BeInDescendingOrder();
    }

    [Fact]
    public async Task SearchAsync_ForDuneMessiah_ShouldPreferEnglishNewestEdition()
    {
        var sut = CreateProvider(Fixtures("dune-messiah-search.json", "dune-messiah-editions.json"));

        var candidates = (await sut.SearchAsync("Books", "Dune Messiah", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().HaveCount(9);
        candidates[0].ExternalId.Should().Be("31260453");
        candidates[0].Year.Should().Be(2023);
        candidates[1].ExternalId.Should().Be("29660797");
        candidates[2].ExternalId.Should().Be("30648316");
    }

    [Fact]
    public async Task SearchAsync_ShouldPutEnglishEditionsBeforeNewerTranslations()
    {
        var search = SearchJson(
            Book(1, "Animal Farm", 1945, "https://assets.example/animal-farm.jpg", ratings: 1000));
        var editions = EditionsJson(1, "Animal Farm", 1945,
            Edition(10, "Animal Farm", "1945-08-17", "en", "https://assets.example/en-1945.jpg"),
            Edition(11, "Rebelión en la granja", "2021-03-24", "es", "https://assets.example/es-2021.jpg"),
            Edition(12, "Animal Farm", "2018-05-01", "en", "https://assets.example/en-2018.jpg"),
            Edition(13, "Farm der Tiere", "2024-01-01", "de", "https://assets.example/de-2024.jpg"));
        var sut = CreateProvider(new HardcoverStubHandler((_, body, _) =>
            HardcoverStubHandler.JsonResponse(
                body!.Contains("SearchBooks", StringComparison.Ordinal) ? search : editions)));

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Select(candidate => candidate.ExternalId)
            .Should().Equal("12", "10", "13", "11");
        candidates[0].Year.Should().Be(2018);
        candidates[1].Year.Should().Be(1945);
    }

    [Fact]
    public async Task SearchAsync_ShouldMatchTheQueryOnWordBoundaries()
    {
        var search = SearchJson(
            Book(1, "Animal Farming", 2020, "https://assets.example/farming.jpg", ratings: 1000),
            Book(2, "Animal Farm", 1945, "https://assets.example/animal-farm.jpg", ratings: 1));
        var editions = EditionsJson(2, "Animal Farm", 1945,
            Edition(20, "Animal Farm", "2020-01-01", "en", "https://assets.example/cover-2.jpg"));
        var sut = CreateProvider(new HardcoverStubHandler((_, body, _) =>
            HardcoverStubHandler.JsonResponse(
                body!.Contains("SearchBooks", StringComparison.Ordinal) ? search : editions)));

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().ContainSingle();
        candidates[0].Title.Should().Be("Animal Farm");
        candidates[0].ExternalId.Should().Be("20");
    }

    [Fact]
    public async Task SearchAsync_ShouldDropBooksWithoutACover()
    {
        var search = SearchJson(
            Book(1, "Animal Farm", 1945, null, ratings: 1000),
            Book(2, "Animal Farm", 1945, "https://assets.example/second.jpg", ratings: 1));
        var editions = EditionsJson(2, "Animal Farm", 1945,
            Edition(20, "Animal Farm", "1945-01-01", "en", "https://assets.example/cover-2.jpg"));
        var handler = new HardcoverStubHandler((_, body, _) =>
            HardcoverStubHandler.JsonResponse(
                body!.Contains("SearchBooks", StringComparison.Ordinal) ? search : editions));
        var sut = CreateProvider(handler);

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().ContainSingle();
        candidates[0].ExternalId.Should().Be("20");
        handler.Requests[1].Body.Should().Contain("\"id\":2");
    }

    [Fact]
    public async Task SearchAsync_WithFewerThanThreeEditionCovers_ShouldFillFromOtherSearchBooks()
    {
        var search = SearchJson(
            Book(1, "Animal Farm", 1945, "https://assets.example/animal-farm.jpg", ratings: 1000),
            Book(2, "Animal Farm: A Fairy Story", 1946, "https://assets.example/other-1.jpg", ratings: 100),
            Book(3, "Animal Farm", 1947, "https://assets.example/other-2.jpg", ratings: 50));
        var editions = EditionsJson(1, "Animal Farm", 1945,
            Edition(10, "Animal Farm", "2020-01-01", "en", "https://assets.example/cover-1.jpg"));
        var sut = CreateProvider(new HardcoverStubHandler((_, body, _) =>
            HardcoverStubHandler.JsonResponse(
                body!.Contains("SearchBooks", StringComparison.Ordinal) ? search : editions)));

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().HaveCount(3);
        candidates[0].ExternalId.Should().Be("10");
        candidates[1].ExternalId.Should().Be("2");
        candidates[2].ExternalId.Should().Be("3");
        candidates[1].Title.Should().Be("Animal Farm: A Fairy Story");
        candidates[1].Year.Should().Be(1946);
    }

    [Fact]
    public async Task SearchAsync_ShouldDeduplicateCoverUrls()
    {
        var search = SearchJson(
            Book(1, "Animal Farm", 1945, "https://assets.example/animal-farm.jpg", ratings: 1000));
        var editions = EditionsJson(1, "Animal Farm", 1945,
            Edition(10, "Animal Farm", "2020-01-01", "en", "https://assets.example/cover.jpg"),
            Edition(11, "Animal Farm", "2019-01-01", "en", "https://assets.example/cover.jpg"),
            Edition(12, "Animal Farm", "2018-01-01", "en", "https://assets.example/cover-2.jpg"),
            Edition(13, "Animal Farm", "1945-01-01", "en", "https://assets.example/cover-3.jpg"));
        var sut = CreateProvider(new HardcoverStubHandler((_, body, _) =>
            HardcoverStubHandler.JsonResponse(
                body!.Contains("SearchBooks", StringComparison.Ordinal) ? search : editions)));

        var candidates = (await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None))
            .ToArray();

        candidates.Should().HaveCount(3);
        candidates.Select(candidate => candidate.ImageUrl).Should().OnlyHaveUniqueItems();
        candidates[0].ExternalId.Should().Be("10");
    }

    [Fact]
    public async Task SearchAsync_ShouldSendOneBearerPrefixAndTheGraphQlBody()
    {
        var handler = Fixtures("animal-farm-search.json", "animal-farm-editions.json");
        var sut = CreateProvider(handler, new HardcoverOptions { ApiToken = $"Bearer {Token}" });

        await sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None);

        handler.Requests.Should().HaveCount(2);
        var search = handler.Requests[0];
        search.Method.Should().Be(HttpMethod.Post);
        search.Uri.Should().Be(HardcoverImageSearchProvider.BaseUrl);
        search.Authorization.Should().Be($"Bearer {Token}");
        search.Body.Should().Contain("SearchBooks");
        search.Body.Should().Contain("Animal Farm");
        search.Body.Should().NotContain(Token);

        var editions = handler.Requests[1];
        editions.Authorization.Should().Be($"Bearer {Token}");
        editions.Body.Should().Contain("BookEditions");
        editions.Body.Should().NotContain("SearchBooks");
    }

    [Fact]
    public async Task SearchAsync_WithZeroLimitOrAnotherCategory_ShouldNotCallTheProvider()
    {
        var handler = HardcoverStubHandler.Json("{}");
        var sut = CreateProvider(handler);

        (await sut.SearchAsync("Movies", "Animal Farm", 9, CancellationToken.None)).Should().BeEmpty();
        (await sut.SearchAsync("Books", "Animal Farm", 0, CancellationToken.None)).Should().BeEmpty();

        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public void Provider_ShouldClaimOnlyTheBooksCategory()
    {
        var sut = CreateProvider(HardcoverStubHandler.Json("{}"));

        sut.SupportedCategories.Should().BeEquivalentTo("Books");
        sut.SourceName.Should().Be("Hardcover");
    }

    [Fact]
    public async Task SearchAsync_WithoutAToken_ShouldReportUnconfiguredAndSkipTheHttpCall()
    {
        var handler = HardcoverStubHandler.Json("{}");
        var sut = CreateProvider(handler, new HardcoverOptions());

        Func<Task> action = () => sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.NotConfiguredMessage);
        handler.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SearchAsync_WithOnlyABearerPrefix_ShouldReportUnconfiguredAndSkipTheHttpCall()
    {
        var handler = HardcoverStubHandler.Json("{}");
        var sut = CreateProvider(handler, new HardcoverOptions { ApiToken = "Bearer " });

        Func<Task> action = () => sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.NotConfiguredMessage);
        handler.CallCount.Should().Be(0);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task SearchAsync_WhenTheTokenIsRejected_ShouldReportAConfigurationErrorWithoutRetrying(
        HttpStatusCode statusCode)
    {
        var handler = HardcoverStubHandler.Status(statusCode, """{ "error": "token rejected" }""");
        var sut = CreateProvider(handler);

        Func<Task> action = () => sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ConfigurationErrorMessage);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task SearchAsync_WhenHardcoverRateLimits_ShouldReportAFixedSentence()
    {
        var logger = new CapturingLogger<HardcoverImageSearchProvider>();
        var handler = HardcoverStubHandler.Status(
            HttpStatusCode.TooManyRequests,
            $$"""{ "error": "Slow down, {{Token}}" }""");
        var sut = CreateProvider(handler, logger: logger);

        Func<Task> action = () => sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None);

        var exception = (await action.Should().ThrowAsync<ImageSearchUnavailableException>()).Which;
        exception.Message.Should().Be(ImageSearchUnavailableException.ProviderFailedMessage);
        exception.Message.Should().NotContain(Token);
        logger.Entries.Should().NotContain(entry => entry.Contains(Token, StringComparison.Ordinal));
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task SearchAsync_WhenTheRequestFails_ShouldNotLogTheTokenUrlBodyOrSearchTerm()
    {
        const string url = "https://api.hardcover.app/v1/graphql";
        const string body = """{"query":"query SearchBooks { search(query: \"Animal Farm\") }"}""";
        const string searchTerm = "Animal Farm";
        var logger = new CapturingLogger<HardcoverImageSearchProvider>();
        var handler = new HardcoverStubHandler((_, _, _) =>
            throw new HttpRequestException(
                $"Failed {url} with Authorization Bearer {Token}, body {body}, term {searchTerm}"));
        var sut = CreateProvider(handler, logger: logger);

        Func<Task> action = () => sut.SearchAsync("Books", searchTerm, 9, CancellationToken.None);

        await action.Should()
            .ThrowAsync<ImageSearchUnavailableException>()
            .WithMessage(ImageSearchUnavailableException.ProviderFailedMessage);
        logger.Entries.Should().NotContain(entry =>
            entry.Contains(url, StringComparison.Ordinal) ||
            entry.Contains(Token, StringComparison.Ordinal) ||
            entry.Contains(body, StringComparison.Ordinal) ||
            entry.Contains(searchTerm, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchAsync_WithTenConcurrentCalls_ShouldKeepAtMostFourRequestsOpen()
    {
        var handler = new HardcoverStubHandler((_, _, _) =>
            HardcoverStubHandler.JsonResponse(SearchJson()))
        {
            Delay = TimeSpan.FromMilliseconds(300)
        };
        using var limiter = new HardcoverRequestLimiter(TimeProvider.System);
        var sut = CreateProvider(handler, limiter: limiter);

        await Task.WhenAll(
            Enumerable.Range(0, 10)
                .Select(_ => sut.SearchAsync("Books", "Animal Farm", 9, CancellationToken.None)));

        handler.CallCount.Should().Be(10);
        handler.MaxConcurrency.Should().BeLessThanOrEqualTo(HardcoverRequestLimiter.MaxConcurrentRequests);
        handler.MaxConcurrency.Should().BeGreaterThan(1);
    }

    private static HardcoverStubHandler Fixtures(string searchFixture, string editionsFixture) =>
        HardcoverStubHandler.Fixtures(
            HardcoverFixtures.Read(searchFixture),
            HardcoverFixtures.Read(editionsFixture));

    private static HardcoverImageSearchProvider CreateProvider(
        HttpMessageHandler handler,
        HardcoverOptions? options = null,
        ILogger<HardcoverImageSearchProvider>? logger = null,
        HardcoverRequestLimiter? limiter = null)
    {
        var resolved = options ?? new HardcoverOptions { ApiToken = Token };
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri(HardcoverImageSearchProvider.BaseUrl, UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(10)
        };

        return new HardcoverImageSearchProvider(
            client,
            limiter ?? new HardcoverRequestLimiter(TimeProvider.System),
            Options.Create(resolved),
            logger ?? Mock.Of<ILogger<HardcoverImageSearchProvider>>());
    }

    private static object Book(
        int id,
        string title,
        int? year,
        string? imageUrl,
        int ratings = 0,
        int reads = 0) =>
        new Dictionary<string, object?>
        {
            ["id"] = id,
            ["title"] = title,
            ["release_year"] = year,
            ["ratings_count"] = ratings,
            ["users_read_count"] = reads,
            ["image"] = imageUrl is null
                ? null
                : new Dictionary<string, object?> { ["url"] = imageUrl }
        };

    private static object Edition(
        int id,
        string title,
        string? releaseDate,
        string? languageCode,
        string? imageUrl,
        string? format = null) =>
        new Dictionary<string, object?>
        {
            ["id"] = id,
            ["title"] = title,
            ["release_date"] = releaseDate,
            ["release_year"] = (int?)null,
            ["edition_format"] = format,
            ["language"] = languageCode is null
                ? null
                : new Dictionary<string, object?>
                {
                    ["code2"] = languageCode,
                    ["language"] = languageCode == "en" ? "English" : "Other"
                },
            ["image"] = imageUrl is null
                ? null
                : new Dictionary<string, object?> { ["url"] = imageUrl }
        };

    private static string SearchJson(params object[] documents)
    {
        var hits = documents
            .Select(document => new Dictionary<string, object?> { ["document"] = document })
            .ToArray();

        return JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["data"] = new Dictionary<string, object?>
            {
                ["search"] = new Dictionary<string, object?>
                {
                    ["ids"] = Array.Empty<int>(),
                    ["results"] = new Dictionary<string, object?> { ["hits"] = hits }
                }
            }
        });
    }

    private static string EditionsJson(
        int bookId,
        string bookTitle,
        int? bookYear,
        params object[] editions) =>
        JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["data"] = new Dictionary<string, object?>
            {
                ["books"] = new[]
                {
                    new Dictionary<string, object?>
                    {
                        ["id"] = bookId,
                        ["title"] = bookTitle,
                        ["release_year"] = bookYear,
                        ["editions"] = editions
                    }
                }
            }
        });
}
