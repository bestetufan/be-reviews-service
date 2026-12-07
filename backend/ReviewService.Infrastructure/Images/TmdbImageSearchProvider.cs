using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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
/// Candidate posters from TMDB: <c>search/movie</c> for movies and
/// <c>search/tv</c> for series. The provider only maps and filters; it never
/// downloads an image or stores anything.
///
/// Failures are logged with the reason and reported upwards as a fixed sentence,
/// so a key, an upstream URL or a response body never reaches the administrator.
/// </summary>
public class TmdbImageSearchProvider : IImageSearchProvider
{
    private const string MoviesCategory = "Movies";

    private const string SeriesCategory = "Series";

    private const string SourceLabel = "TMDB";

    private static readonly string[] CategoryNames = [MoviesCategory, SeriesCategory];

    private readonly HttpClient _httpClient;
    private readonly TmdbOptions _options;
    private readonly ILogger<TmdbImageSearchProvider> _logger;

    public TmdbImageSearchProvider(
        HttpClient httpClient,
        IOptions<TmdbOptions> options,
        ILogger<TmdbImageSearchProvider> logger)
    {
        _httpClient = httpClient;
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
        if (!_options.IsConfigured)
        {
            throw new ImageSearchUnavailableException(ImageSearchUnavailableException.NotConfiguredMessage);
        }

        if (limit <= 0)
        {
            return [];
        }

        // TMDB calls the catalogue "movie" or "tv"; the stored category name is
        // the only mapping the API offers, and these two are the ones it claims.
        var mediaType = categoryName.Equals(SeriesCategory, StringComparison.OrdinalIgnoreCase)
            ? "tv"
            : "movie";

        using var request = BuildRequest(mediaType, query);

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("TMDB did not answer within the client timeout.");
            throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("TMDB could not be reached.");
            throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // 401 means a bad key, 429 a rate limit; neither is the
                // administrator's business beyond "try again later".
                _logger.LogWarning(
                    "TMDB answered {StatusCode} for a {MediaType} search.",
                    (int)response.StatusCode,
                    mediaType);

                throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
            }

            TmdbSearchResponse? payload;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<TmdbSearchResponse>(cancellationToken: ct);
            }
            catch (JsonException)
            {
                _logger.LogWarning("TMDB answered with a body that is not a search response.");
                throw new ImageSearchUnavailableException(ImageSearchUnavailableException.ProviderFailedMessage);
            }

            return Map(payload, limit);
        }
    }

    private HttpRequestMessage BuildRequest(string mediaType, string query)
    {
        var path = $"search/{mediaType}?query={Uri.EscapeDataString(query)}&include_adult=false&language=en-US&page=1";

        // The v4 token travels in the header; the v3 key belongs in the query.
        if (!string.IsNullOrWhiteSpace(_options.ReadAccessToken))
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ReadAccessToken);

            return request;
        }

        return new HttpRequestMessage(
            HttpMethod.Get,
            $"{path}&api_key={Uri.EscapeDataString(_options.ApiKey!)}");
    }

    private IReadOnlyCollection<ImageCandidate> Map(TmdbSearchResponse? payload, int limit)
    {
        if (payload?.Results is null)
        {
            return [];
        }

        var imageBase = _options.ImageBaseUrl.TrimEnd('/');

        return payload.Results
            .Where(result => !string.IsNullOrWhiteSpace(result.PosterPath))
            .Where(result => !string.IsNullOrWhiteSpace(result.Title ?? result.Name))
            .Select(result => new ImageCandidate
            {
                Title = (result.Title ?? result.Name)!.Trim(),
                Year = YearOf(result.ReleaseDate ?? result.FirstAirDate),
                ImageUrl = $"{imageBase}{result.PosterPath}",
                SourceName = SourceLabel,
                ExternalId = result.Id.ToString(CultureInfo.InvariantCulture)
            })
            .Take(limit)
            .ToArray();
    }

    /// <summary>
    /// TMDB dates arrive as yyyy-MM-dd and can be empty; only a real four-digit
    /// year is worth showing next to a title.
    /// </summary>
    private static int? YearOf(string? date)
    {
        if (date is not { Length: >= 4 })
        {
            return null;
        }

        return int.TryParse(date.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? year
            : null;
    }

    // The payload is snake_case and only these fields matter; the rest of the
    // response (overview, vote average, genre ids) is deliberately ignored.
    private sealed class TmdbSearchResponse
    {
        [JsonPropertyName("results")]
        public List<TmdbResult>? Results { get; set; }
    }

    private sealed class TmdbResult
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        [JsonPropertyName("first_air_date")]
        public string? FirstAirDate { get; set; }

        [JsonPropertyName("poster_path")]
        public string? PosterPath { get; set; }
    }
}
