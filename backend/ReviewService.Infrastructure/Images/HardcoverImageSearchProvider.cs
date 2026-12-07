using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Images;
using ReviewService.Application.Models;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Infrastructure.Images;

/// <summary>
/// Candidate book covers from Hardcover's GraphQL catalogue. A search returns
/// book records through the catalogue's own <c>search</c> field, because the
/// published API does not expose the text-search operators. The provider keeps
/// the best title match, reads that book's editions, and returns one candidate
/// per edition cover.
///
/// Hardcover requires a bearer token limited to <c>read:catalog</c>. The token,
/// the request body, the search term and the upstream URL never reach a log;
/// failures are reported as fixed sentences. A missing token answers "not
/// configured", a rejected token answers "configuration error", and a rate
/// limit answers the fixed unavailable sentence.
/// </summary>
public class HardcoverImageSearchProvider : IImageSearchProvider
{
    public const string BaseUrl = "https://api.hardcover.app/v1/graphql";

    private const string BooksCategory = "Books";

    private const string SourceLabel = "Hardcover";

    /// <summary>The picker's own cap; the provider never returns more.</summary>
    private const int MaxCandidates = 9;

    /// <summary>Hardcover's search answer is asked for at most this many books.</summary>
    private const int SearchPerPage = 20;

    /// <summary>
    /// A book with fewer cover editions than this gets the remaining slots
    /// filled from the other search results.
    /// </summary>
    private const int MinimumEditionCandidatesBeforeFallback = 3;

    private static readonly string[] CategoryNames = [BooksCategory];

    private const string SearchQuery = """
        query SearchBooks($query: String!, $perPage: Int!, $page: Int!) {
          search(query: $query, query_type: "Book", per_page: $perPage, page: $page) {
            ids
            results
          }
        }
        """;

    private const string EditionsQuery = """
        query BookEditions($id: Int!) {
          books(where: { id: { _eq: $id } }, limit: 1) {
            id
            title
            release_year
            editions(where: { image_id: { _is_null: false } }, limit: 40) {
              id
              title
              release_date
              release_year
              edition_format
              language { code2 language }
              image { url }
            }
          }
        }
        """;

    private readonly HttpClient _httpClient;
    private readonly HardcoverRequestLimiter _limiter;
    private readonly HardcoverOptions _options;
    private readonly ILogger<HardcoverImageSearchProvider> _logger;

    public HardcoverImageSearchProvider(
        HttpClient httpClient,
        HardcoverRequestLimiter limiter,
        IOptions<HardcoverOptions> options,
        ILogger<HardcoverImageSearchProvider> logger)
    {
        _httpClient = httpClient;
        _limiter = limiter;
        _options = options.Value;
        _logger = logger;
    }

    public string SourceName => SourceLabel;

    public IReadOnlyCollection<string> SupportedCategories => CategoryNames;

    public async Task<IReadOnlyCollection<ImageCandidate>> SearchAsync(
        string categoryName,
        string query,
        int limit,
        CancellationToken ct)
    {
        // The resolver only sends the categories this provider claims; anything
        // else is a caller mistake and must not become an outbound request.
        if (!categoryName.Equals(BooksCategory, StringComparison.OrdinalIgnoreCase) || limit <= 0)
        {
            return [];
        }

        var accessToken = NormalizeToken(_options.ApiToken);
        if (accessToken.Length == 0)
        {
            // The configured token can be empty when it held only a "Bearer "
            // prefix; that is the same as no token at all.
            _logger.LogWarning("Hardcover is not configured.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.NotConfiguredMessage);
        }

        var searchTerm = NormalizeWhitespace(query);
        if (searchTerm.Length == 0)
        {
            return [];
        }

        var wanted = Math.Min(limit, MaxCandidates);
        var normalizedQuery = Normalize(searchTerm);

        var search = await SendGraphQlAsync<SearchResponse>(
            SearchQuery,
            new { query = searchTerm, perPage = SearchPerPage, page = 1 },
            accessToken,
            ct);

        var hits = search.Data?.Search?.Results?.Hits;
        if (hits is null)
        {
            _logger.LogWarning("Hardcover answered without a search result list.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }

        var books = RankBooks(hits, normalizedQuery);
        if (books.Count == 0)
        {
            return [];
        }

        var best = books[0];
        var editions = await SendGraphQlAsync<EditionsResponse>(
            EditionsQuery,
            new { id = best.Id },
            accessToken,
            ct);

        var book = editions.Data?.Books?.FirstOrDefault();
        if (book is null)
        {
            _logger.LogWarning("Hardcover answered without the requested book.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }

        var candidates = MapEditions(book, wanted);
        if (candidates.Count < MinimumEditionCandidatesBeforeFallback)
        {
            AddFallbackCovers(candidates, books, wanted);
        }

        return candidates;
    }

    private async Task<T> SendGraphQlAsync<T>(
        string query,
        object variables,
        string accessToken,
        CancellationToken ct)
        where T : class
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, string.Empty)
        {
            Content = JsonContent.Create(new { query, variables })
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        // The concurrency slot is held until the response body has been read:
        // a request that is still streaming is still in flight, and the
        // published limit is about open requests, not completed sends.
        await _limiter.WaitAsync(ct);
        try
        {
            using var response = await _httpClient.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                // 401 means an invalid or expired token; 403 means the token
                // lacks read:catalog. Retrying cannot help either, so the
                // administrator gets the fixed configuration sentence. 429 is
                // the published rate limit. The status is useful; the body,
                // the URL and the token are not.
                _logger.LogWarning(
                    "Hardcover answered {StatusCode} for a books request.",
                    (int)response.StatusCode);

                throw response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
                    ? new ImageSearchUnavailableException(
                        ImageSearchUnavailableException.ConfigurationErrorMessage)
                    : new ImageSearchUnavailableException(
                        ImageSearchUnavailableException.ProviderFailedMessage);
            }

            T? payload;
            try
            {
                payload = await response.Content
                    .ReadFromJsonAsync<T>(cancellationToken: ct);
            }
            catch (JsonException)
            {
                _logger.LogWarning("Hardcover answered with a body that is not a GraphQL response.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            if (payload is null)
            {
                _logger.LogWarning("Hardcover answered with an empty body.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            return payload;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Hardcover did not answer within the client timeout.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("Hardcover could not be reached.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
        finally
        {
            _limiter.Release();
        }
    }

    /// <summary>
    /// Coverless books are dropped, then the title must contain the whole query
    /// as a word sequence, and the most rated (then most read) book wins. LINQ
    /// ordering is stable, so equal popularity keeps Hardcover's own order.
    /// </summary>
    private static List<SearchDocument> RankBooks(List<SearchHit> hits, string normalizedQuery) =>
        hits
            .Select(hit => hit.Document)
            .Where(document => document is not null)
            .Select(document => document!)
            .Where(document => !string.IsNullOrWhiteSpace(document.Title))
            .Where(document => !string.IsNullOrWhiteSpace(document.Image?.Url))
            .Where(document => IsWordBoundaryMatch(document.Title!, normalizedQuery))
            .OrderByDescending(document => document.RatingsCount ?? int.MinValue)
            .ThenByDescending(document => document.UsersReadCount ?? int.MinValue)
            .ToList();

    /// <summary>
    /// English editions come first, then the newest year; an edition without a
    /// year goes last. The image URL is what the picker shows, so it is the
    /// deduplication key.
    /// </summary>
    private static List<ImageCandidate> MapEditions(BookNode book, int limit)
    {
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var candidates = new List<ImageCandidate>(limit);

        var orderedEditions = (book.Editions ?? [])
            .Where(edition => !string.IsNullOrWhiteSpace(edition.Image?.Url))
            .OrderByDescending(edition => IsEnglish(edition.Language))
            .ThenByDescending(edition => YearOf(edition) ?? int.MinValue);

        foreach (var edition in orderedEditions)
        {
            if (candidates.Count >= limit)
            {
                break;
            }

            var imageUrl = edition.Image!.Url!.Trim();
            if (!seenUrls.Add(imageUrl))
            {
                continue;
            }

            var title = FirstNonBlank(edition.Title, book.Title);
            if (title is null)
            {
                continue;
            }

            candidates.Add(new ImageCandidate
            {
                Title = title,
                Year = YearOf(edition),
                ImageUrl = imageUrl,
                SourceName = SourceLabel,
                ExternalId = edition.Id.ToString(CultureInfo.InvariantCulture)
            });
        }

        return candidates;
    }

    /// <summary>
    /// A book with too few cover editions borrows the remaining slots from the
    /// other title matches. Those covers arrive at book level, so the chapter
    /// id is used as the external id and the book year as the year.
    /// </summary>
    private static void AddFallbackCovers(
        List<ImageCandidate> candidates,
        List<SearchDocument> books,
        int limit)
    {
        var seenUrls = candidates
            .Select(candidate => candidate.ImageUrl)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selectedId = books[0].Id;

        foreach (var book in books)
        {
            if (candidates.Count >= limit)
            {
                break;
            }

            if (book.Id == selectedId)
            {
                continue;
            }

            var imageUrl = book.Image?.Url?.Trim();
            var title = book.Title?.Trim();

            if (string.IsNullOrWhiteSpace(imageUrl) ||
                string.IsNullOrWhiteSpace(title) ||
                !seenUrls.Add(imageUrl))
            {
                continue;
            }

            candidates.Add(new ImageCandidate
            {
                Title = title,
                Year = YearOf(book.ReleaseYear),
                ImageUrl = imageUrl,
                SourceName = SourceLabel,
                ExternalId = book.Id.ToString(CultureInfo.InvariantCulture)
            });
        }
    }

    /// <summary>
    /// Hardcover stores a full asset URL on both the book and the edition, so
    /// each candidate keeps that address; it is the same address the form
    /// stores, like the TMDB, AniList and IGDB candidates.
    /// </summary>
    private static int? YearOf(EditionNode edition)
    {
        if (edition.ReleaseDate is { Year: > 0 } releaseDate)
        {
            return releaseDate.Year;
        }

        return edition.ReleaseYear is > 0 ? edition.ReleaseYear : null;
    }

    private static int? YearOf(int? year) => year is > 0 ? year : null;

    private static bool IsEnglish(HardcoverLanguage? language) =>
        string.Equals(language?.Code2, "en", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(language?.Language, "English", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Lowercase, accent-free words separated by one space. Matching adds a
    /// space around both sides, so "animal farm" does not match "animal
    /// farming" and "martin eden" does not match "martin eden's fan club".
    /// </summary>
    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var normalized = new StringBuilder(decomposed.Length);
        var previousWasSpace = true;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                normalized.Append(char.ToLowerInvariant(character));
                previousWasSpace = false;
            }
            else if (!previousWasSpace)
            {
                normalized.Append(' ');
                previousWasSpace = true;
            }
        }

        if (normalized.Length > 0 && normalized[^1] == ' ')
        {
            normalized.Length--;
        }

        return normalized.ToString();
    }

    private static bool IsWordBoundaryMatch(string title, string normalizedQuery)
    {
        if (normalizedQuery.Length == 0)
        {
            return false;
        }

        var normalizedTitle = Normalize(title);

        return $" {normalizedTitle} ".Contains(
            $" {normalizedQuery} ",
            StringComparison.Ordinal);
    }

    private static string NormalizeWhitespace(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// A token copied from the Hardcover settings may already carry the
    /// "Bearer " prefix. It is removed once and the header adds exactly one.
    /// </summary>
    private static string NormalizeToken(string? token)
    {
        var trimmed = token?.Trim() ?? string.Empty;

        if (trimmed.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return trimmed.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? trimmed["Bearer ".Length..].Trim()
            : trimmed;
    }

    private static string? FirstNonBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    // The payload is a GraphQL envelope; only the fields the picker needs are
    // mapped, and the rest of the answer is deliberately ignored.
    private sealed class SearchResponse
    {
        [JsonPropertyName("data")]
        public SearchData? Data { get; set; }
    }

    private sealed class SearchData
    {
        [JsonPropertyName("search")]
        public SearchPayload? Search { get; set; }
    }

    private sealed class SearchPayload
    {
        [JsonPropertyName("results")]
        public SearchResults? Results { get; set; }
    }

    private sealed class SearchResults
    {
        [JsonPropertyName("hits")]
        public List<SearchHit>? Hits { get; set; }
    }

    private sealed class SearchHit
    {
        [JsonPropertyName("document")]
        public SearchDocument? Document { get; set; }
    }

    private sealed class SearchDocument
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("release_year")]
        public int? ReleaseYear { get; set; }

        [JsonPropertyName("ratings_count")]
        public int? RatingsCount { get; set; }

        [JsonPropertyName("users_read_count")]
        public int? UsersReadCount { get; set; }

        [JsonPropertyName("image")]
        public HardcoverImage? Image { get; set; }
    }

    private sealed class EditionsResponse
    {
        [JsonPropertyName("data")]
        public EditionsData? Data { get; set; }
    }

    private sealed class EditionsData
    {
        [JsonPropertyName("books")]
        public List<BookNode>? Books { get; set; }
    }

    private sealed class BookNode
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("release_year")]
        public int? ReleaseYear { get; set; }

        [JsonPropertyName("editions")]
        public List<EditionNode>? Editions { get; set; }
    }

    private sealed class EditionNode
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("release_date")]
        public DateOnly? ReleaseDate { get; set; }

        [JsonPropertyName("release_year")]
        public int? ReleaseYear { get; set; }

        [JsonPropertyName("edition_format")]
        public string? EditionFormat { get; set; }

        [JsonPropertyName("language")]
        public HardcoverLanguage? Language { get; set; }

        [JsonPropertyName("image")]
        public HardcoverImage? Image { get; set; }
    }

    private sealed class HardcoverLanguage
    {
        [JsonPropertyName("code2")]
        public string? Code2 { get; set; }

        [JsonPropertyName("language")]
        public string? Language { get; set; }
    }

    private sealed class HardcoverImage
    {
        [JsonPropertyName("id")]
        public long? Id { get; set; }

        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}
