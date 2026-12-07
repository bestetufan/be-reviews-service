using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Exceptions;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Infrastructure.Images;

/// <summary>
/// Owns the Twitch app access token IGDB needs. The token is cached in memory
/// and refreshed once when it is within a minute of expiry; a semaphore makes
/// concurrent callers share one refresh. Tokens, client ids, client secrets and
/// request bodies are never logged.
/// </summary>
public sealed class IgdbTokenService : IDisposable
{
    public const string HttpClientName = "IgdbToken";

    private const int RefreshMarginSeconds = 60;

    private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(RefreshMarginSeconds);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IgdbOptions _options;
    private readonly ILogger<IgdbTokenService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    private string? _accessToken;
    private DateTimeOffset _expiresAt;

    public IgdbTokenService(
        IHttpClientFactory httpClientFactory,
        IOptions<IgdbOptions> options,
        ILogger<IgdbTokenService> logger,
        TimeProvider timeProvider)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        var token = _accessToken;
        if (IsUsable(token))
        {
            return token!;
        }

        await _refreshGate.WaitAsync(ct);
        try
        {
            if (IsUsable(_accessToken))
            {
                return _accessToken!;
            }

            var response = await RequestTokenAsync(ct);

            _accessToken = response.AccessToken!;
            _expiresAt = _timeProvider.GetUtcNow().AddSeconds(response.ExpiresIn);

            return _accessToken;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    /// <summary>
    /// Drops a token that IGDB rejected. The compare keeps a refresh that
    /// another request already completed from being thrown away.
    /// </summary>
    public void Invalidate(string? token)
    {
        if (token is not null &&
            string.Equals(_accessToken, token, StringComparison.Ordinal))
        {
            _accessToken = null;
        }
    }

    private bool IsUsable(string? token) =>
        token is not null && _timeProvider.GetUtcNow() < _expiresAt - RefreshMargin;

    private async Task<IgdbTokenResponse> RequestTokenAsync(CancellationToken ct)
    {
        var (response, usedQueryString) = await SendTokenRequestAsync(useQueryString: false, ct);

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            // The Twitch docs show the parameters in the query string while the
            // client-credentials reference also documents a form body. Try the
            // documented query-string form once when the body is rejected.
            _logger.LogWarning(
                "Twitch rejected the form-body token request with {StatusCode}; trying the query-string form.",
                (int)response.StatusCode);

            (response, usedQueryString) = await SendTokenRequestAsync(useQueryString: true, ct);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                // The status is useful; the body and the request URL are not.
                _logger.LogWarning(
                    "Twitch token request failed with {StatusCode} using the {Form} form.",
                    (int)response.StatusCode,
                    usedQueryString ? "query-string" : "body");

                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            IgdbTokenResponse? payload;
            try
            {
                payload = await response.Content
                    .ReadFromJsonAsync<IgdbTokenResponse>(cancellationToken: ct);
            }
            catch (JsonException)
            {
                _logger.LogWarning("Twitch answered with a body that is not a token response.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            if (string.IsNullOrWhiteSpace(payload?.AccessToken) || payload.ExpiresIn <= 0)
            {
                _logger.LogWarning("Twitch answered without a usable access token.");
                throw new ImageSearchUnavailableException(
                    ImageSearchUnavailableException.ProviderFailedMessage);
            }

            _logger.LogInformation(
                "Twitch token obtained using the {Form} form.",
                usedQueryString ? "query-string" : "body");

            return payload;
        }
    }

    private async Task<(HttpResponseMessage Response, bool UsedQueryString)> SendTokenRequestAsync(
        bool useQueryString,
        CancellationToken ct)
    {
        using var client = _httpClientFactory.CreateClient(HttpClientName);
        using var request = useQueryString
            ? new HttpRequestMessage(HttpMethod.Post, BuildQueryStringTokenUri())
            : new HttpRequestMessage(HttpMethod.Post, "token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _options.ClientId!,
                    ["client_secret"] = _options.ClientSecret!,
                    ["grant_type"] = "client_credentials"
                })
            };

        try
        {
            var response = await client.SendAsync(request, ct);

            return (response, useQueryString);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning("Twitch did not answer within the client timeout.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
        catch (HttpRequestException)
        {
            _logger.LogWarning("Twitch could not be reached.");
            throw new ImageSearchUnavailableException(
                ImageSearchUnavailableException.ProviderFailedMessage);
        }
    }

    private Uri BuildQueryStringTokenUri()
    {
        var baseUrl = _options.TokenBaseUrl.TrimEnd('/');
        var query = string.Join(
            '&',
            $"client_id={Uri.EscapeDataString(_options.ClientId!)}",
            $"client_secret={Uri.EscapeDataString(_options.ClientSecret!)}",
            "grant_type=client_credentials");

        return new Uri($"{baseUrl}/token?{query}", UriKind.Absolute);
    }

    public void Dispose() => _refreshGate.Dispose();

    private sealed class IgdbTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("expires_in")]
        public long ExpiresIn { get; set; }
    }
}
