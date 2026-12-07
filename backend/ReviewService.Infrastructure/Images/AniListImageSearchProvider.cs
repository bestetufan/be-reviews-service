using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Images;
using ReviewService.Application.Models;

namespace ReviewService.Infrastructure.Images;

/// <summary>
/// Candidate anime covers from AniList's public GraphQL API. The request is a
/// single <c>Page.media</c> query: only the id, the titles, the start year and
/// the cover images are asked for, so the answer stays small.
///
/// No credential is involved (the API is public), but failures are still logged
/// without the request details and reported as a fixed sentence, so an upstream
/// URL or response body never reaches the administrator.
/// </summary>
public class AniListImageSearchProvider : IImageSearchProvider
{
    public const string BaseUrl = "https://graphql.anilist.co/";

    private const string AnimeCategory = "Anime";

    private const string SourceLabel = "AniList";

    private static readonly string[] CategoryNames = [AnimeCategory];

    // AniList sorts a title search by relevance with SEARCH_MATCH; the adult
    // filter keeps the picker to the catalogue the app itself would show.
    private const string SearchQuery = """
        query ($search: String, $page: Int, $perPage: Int) {
          Page(page: $page, perPage: $perPage) {
            media(search: $search, type: ANIME, isAdult: false, sort: SEARCH_MATCH) {
              id
              title { romaji english native }
              startDate { year }
              coverImage { extraLarge large }
            }
          }
        }
        """;

    private readonly HttpClient _httpClient;
    private readonly ILogger<AniListImageSearchProvider> _logger;

    public AniListImageSearchProvider(
        HttpClient httpClient,
        ILogger<AniListImageSearchProvider> logger)
    {
        _httpClient = httpClient;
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
        if (!categoryName.Equals(AnimeCategory, StringComparison.OrdinalIgnoreCase) || limit <= 0)
        {
            return [];
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, string.Empty)
        {
            Content = JsonContent.Create(new AniListRequest
            {
                Query = SearchQuery,
                Variables = new AniListVariables
                {
                    Search = query,
                    Page = 1,
                    PerPage = limit
                }
            })
        };

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("AniList did not answer within the client timeout.");
            throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("AniList could not be reached.");
            throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // 429 is the published rate limit; the body is a GraphQL error
                // and stays out of the log and out of the client's answer.
                _logger.LogWarning(
                    "AniList answered {StatusCode} for an anime search.",
                    (int)response.StatusCode);

                throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
            }

            AniListResponse? payload;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<AniListResponse>(cancellationToken: ct);
            }
            catch (JsonException)
            {
                _logger.LogWarning("AniList answered with a body that is not a search response.");
                throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
            }

            // A GraphQL error arrives with HTTP 200 and no page, so an absent
            // page is a provider failure rather than an empty result.
            var page = payload?.Data?.Page;
            if (page is null)
            {
                _logger.LogWarning("AniList answered without a media page.");
                throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
            }

            return Map(page, limit);
        }
    }

    private static IReadOnlyCollection<ImageCandidate> Map(AniListPage page, int limit)
    {
        if (page.Media is null)
        {
            return [];
        }

        return page.Media
            .Where(media => !string.IsNullOrWhiteSpace(TitleOf(media.Title)))
            // The picker is a poster grid; an entry without cover art has
            // nothing to offer the administrator.
            .Where(media => !string.IsNullOrWhiteSpace(CoverOf(media.CoverImage)))
            .Take(limit)
            .Select(media => new ImageCandidate
            {
                Title = TitleOf(media.Title)!,
                Year = media.StartDate?.Year,
                ImageUrl = CoverOf(media.CoverImage)!,
                SourceName = SourceLabel,
                ExternalId = media.Id.ToString(CultureInfo.InvariantCulture)
            })
            .ToArray();
    }

    /// <summary>
    /// AniList titles are optional per language; the English name is the most
    /// useful next to a cover, with the romaji and native spellings as fallbacks.
    /// </summary>
    private static string? TitleOf(AniListTitle? title)
    {
        var value = new[] { title?.English, title?.Romaji, title?.Native }
            .FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate));

        return value?.Trim();
    }

    /// <summary>
    /// The extra-large cover is the size the poster panel needs; the plain
    /// large one is the fallback, and a media entry without either is skipped.
    /// </summary>
    private static string? CoverOf(AniListCoverImage? coverImage)
    {
        var value = !string.IsNullOrWhiteSpace(coverImage?.ExtraLarge)
            ? coverImage.ExtraLarge
            : coverImage?.Large;

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // GraphQL payloads are camelCase inside "data"; only these fields matter,
    // and the root "Page" keeps its capital initial. The "errors" array is
    // deliberately not modelled: its messages are upstream text that must not
    // reach the log or the administrator.
    private sealed class AniListRequest
    {
        [JsonPropertyName("query")]
        public string Query { get; init; } = string.Empty;

        [JsonPropertyName("variables")]
        public AniListVariables Variables { get; init; } = new();
    }

    private sealed class AniListVariables
    {
        [JsonPropertyName("search")]
        public string Search { get; init; } = string.Empty;

        [JsonPropertyName("page")]
        public int Page { get; init; }

        [JsonPropertyName("perPage")]
        public int PerPage { get; init; }
    }

    private sealed class AniListResponse
    {
        [JsonPropertyName("data")]
        public AniListData? Data { get; set; }
    }

    private sealed class AniListData
    {
        [JsonPropertyName("Page")]
        public AniListPage? Page { get; set; }
    }

    private sealed class AniListPage
    {
        [JsonPropertyName("media")]
        public List<AniListMedia>? Media { get; set; }
    }

    private sealed class AniListMedia
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public AniListTitle? Title { get; set; }

        [JsonPropertyName("startDate")]
        public AniListDate? StartDate { get; set; }

        [JsonPropertyName("coverImage")]
        public AniListCoverImage? CoverImage { get; set; }
    }

    private sealed class AniListTitle
    {
        [JsonPropertyName("romaji")]
        public string? Romaji { get; set; }

        [JsonPropertyName("english")]
        public string? English { get; set; }

        [JsonPropertyName("native")]
        public string? Native { get; set; }
    }

    private sealed class AniListDate
    {
        [JsonPropertyName("year")]
        public int? Year { get; set; }
    }

    private sealed class AniListCoverImage
    {
        [JsonPropertyName("extraLarge")]
        public string? ExtraLarge { get; set; }

        [JsonPropertyName("large")]
        public string? Large { get; set; }
    }
}
