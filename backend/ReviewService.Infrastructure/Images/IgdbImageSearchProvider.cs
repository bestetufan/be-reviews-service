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
/// Candidate game covers from IGDB. A search is an Apicalypse query answered
/// with game records; the provider keeps only games with a cover, drops version
/// records, matches the title on word boundaries, sorts by rating count and
/// returns one candidate per cover.
///
/// IGDB requires a Twitch app access token. The token, the client id, the client
/// secret, the request body and the upstream URL never reach a log; failures are
/// reported as the fixed provider sentence.
/// </summary>
public class IgdbImageSearchProvider : IImageSearchProvider
{
    public const string BaseUrl = "https://api.igdb.com/v4/";

    private const string GamesCategory = "Games";

    private const string SourceLabel = "IGDB";

    private const string CoverBaseUrl = "https://images.igdb.com/igdb/image/upload";

    /// <summary>The picker's own cap; the provider never returns more.</summary>
    private const int MaxCandidates = 9;

    /// <summary>IGDB's search answer is asked for at most this many records.</summary>
    private const int SearchLimit = 20;

    private static readonly string[] CategoryNames = [GamesCategory];

    private readonly HttpClient _httpClient;
    private readonly IgdbTokenService _tokenService;
    private readonly IgdbRequestLimiter _limiter;
    private readonly IgdbOptions _options;
    private readonly ILogger<IgdbImageSearchProvider> _logger;

    public IgdbImageSearchProvider(
        HttpClient httpClient,
        IgdbTokenService tokenService,
        IgdbRequestLimiter limiter,
        IOptions<IgdbOptions> options,
        ILogger<IgdbImageSearchProvider> logger)
    {
        _httpClient = httpClient;
        _tokenService = tokenService;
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
        if (!categoryName.Equals(GamesCategory, StringComparison.OrdinalIgnoreCase) || limit <= 0)
        {
            return [];
        }

        if (!_options.IsConfigured)
        {
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.NotConfiguredMessage);
        }

        var searchTerm = NormalizeWhitespace(query);
        if (searchTerm.Length == 0)
        {
            return [];
        }

        var wanted = Math.Min(limit, MaxCandidates);
        var token = await _tokenService.GetAccessTokenAsync(ct);
        var normalizedQuery = Normalize(searchTerm);
        var response = await SendSearchAsync(searchTerm, token, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // The token may have been revoked or expired early. Ask for one
            // fresh token and retry exactly once.
            response.Dispose();
            _tokenService.Invalidate(token);
            token = await _tokenService.GetAccessTokenAsync(ct);
            response = await SendSearchAsync(searchTerm, token, ct);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // 401 after the retry means the credentials or the token are not
                // accepted; 429 is IGDB's rate limit. Neither body nor URL is
                // useful to the administrator, so only the status is logged.
                _logger.LogWarning(
                    "IGDB answered {StatusCode} for a games search.",
                    (int)response.StatusCode);

                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            List<IgdbGame>? payload;
            try
            {
                payload = await response.Content
                    .ReadFromJsonAsync<List<IgdbGame>>(cancellationToken: ct);
            }
            catch (JsonException)
            {
                _logger.LogWarning("IGDB answered with a body that is not a game list.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            if (payload is null)
            {
                _logger.LogWarning("IGDB answered without a game list.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            return Map(payload, normalizedQuery, wanted);
        }
    }

    private async Task<HttpResponseMessage> SendSearchAsync(
        string searchTerm,
        string token,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "games")
        {
            Content = new StringContent(
                BuildApicalypseQuery(searchTerm),
                Encoding.UTF8,
                "text/plain")
        };

        request.Headers.TryAddWithoutValidation("Client-ID", _options.ClientId);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        await _limiter.WaitAsync(ct);
        try
        {
            return await _httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("IGDB did not answer within the client timeout.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("IGDB could not be reached.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
        finally
        {
            _limiter.Release();
        }
    }

    /// <summary>
    /// The search term is interpolated into a quoted Apicalypse string, so a
    /// backslash and a double quote must be escaped or a crafted title could
    /// append its own query clauses.
    /// </summary>
    internal static string BuildApicalypseQuery(string searchTerm)
    {
        var escaped = searchTerm
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);

        return $"""
            search "{escaped}";
            fields name,first_release_date,cover.image_id,total_rating_count,version_parent;
            where cover != null;
            limit {SearchLimit.ToString(CultureInfo.InvariantCulture)};
            """;
    }

    private IReadOnlyCollection<ImageCandidate> Map(
        List<IgdbGame> games,
        string normalizedQuery,
        int limit)
    {
        var coverBase = $"{CoverBaseUrl}/{_options.CoverSize.Trim('/')}";

        return games
            .Where(game => !string.IsNullOrWhiteSpace(game.Name))
            .Where(game => !string.IsNullOrWhiteSpace(game.Cover?.ImageId))
            .Where(game => game.VersionParent is null)
            .Where(game => IsWordBoundaryMatch(game.Name!, normalizedQuery))
            .OrderByDescending(game => game.TotalRatingCount ?? long.MinValue)
            // Every IGDB game has one cover; a duplicate cover would only repeat
            // the same poster in the picker.
            .GroupBy(game => game.Cover!.ImageId!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(limit)
            .Select(game => new ImageCandidate
            {
                Title = game.Name!.Trim(),
                Year = YearOf(game.FirstReleaseDate),
                ImageUrl = $"{coverBase}/{game.Cover!.ImageId!.Trim()}.jpg",
                SourceName = SourceLabel,
                ExternalId = game.Id.ToString(CultureInfo.InvariantCulture)
            })
            .ToArray();
    }

    /// <summary>
    /// A unix timestamp in seconds; IGDB omits it for unreleased or undated
    /// games. An out-of-range value is dropped rather than failing the search.
    /// </summary>
    private static int? YearOf(long? unixSeconds)
    {
        if (unixSeconds is not > 0)
        {
            return null;
        }

        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds.Value).UtcDateTime.Year;
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>
    /// Lowercase, accent-free words separated by one space. Matching adds a
    /// space around both sides, so "hades" does not match "hadestown" and
    /// "resident evil 4" does not match "resident evil 40".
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

    // The payload uses IGDB's field names; every other field is deliberately
    // ignored. version_parent is present on a version or bundle record.
    private sealed class IgdbGame
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("first_release_date")]
        public long? FirstReleaseDate { get; set; }

        [JsonPropertyName("cover")]
        public IgdbCover? Cover { get; set; }

        [JsonPropertyName("total_rating_count")]
        public long? TotalRatingCount { get; set; }

        [JsonPropertyName("version_parent")]
        public long? VersionParent { get; set; }
    }

    private sealed class IgdbCover
    {
        [JsonPropertyName("image_id")]
        public string? ImageId { get; set; }
    }
}
