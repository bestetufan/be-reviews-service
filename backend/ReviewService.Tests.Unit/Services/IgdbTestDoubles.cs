using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;

namespace ReviewService.Tests.Unit.Services;

/// <summary>
/// Small doubles shared by the IGDB tests: a handler that records every request,
/// a factory that returns a client over that handler, a controllable clock for
/// the token cache, and a logger that keeps every rendered entry.
/// </summary>
internal sealed class IgdbStubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _respond;
    private readonly object _requestsLock = new();
    private int _requestCount;
    private int _currentConcurrency;
    private int _maxConcurrency;

    public IgdbStubHandler(Func<HttpRequestMessage, int, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public List<RecordedIgdbRequest> Requests { get; } = [];

    public TimeSpan Delay { get; init; }

    public int CallCount => Volatile.Read(ref _requestCount);

    public int MaxConcurrency => Volatile.Read(ref _maxConcurrency);

    public static IgdbStubHandler Json(string body) =>
        new((_, _) => JsonResponse(body));

    public static IgdbStubHandler Status(HttpStatusCode statusCode, string body = "") =>
        new((_, _) => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });

    public static HttpResponseMessage JsonResponse(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var index = Interlocked.Increment(ref _requestCount) - 1;
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        lock (_requestsLock)
        {
            Requests.Add(new RecordedIgdbRequest(
                request.Method,
                request.RequestUri!.ToString(),
                request.Headers.Authorization?.ToString(),
                request.Headers.TryGetValues("Client-ID", out var clientIds)
                    ? string.Join(",", clientIds)
                    : null,
                body));
        }

        var current = Interlocked.Increment(ref _currentConcurrency);
        UpdateMaxConcurrency(current);

        try
        {
            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            return _respond(request, index);
        }
        finally
        {
            Interlocked.Decrement(ref _currentConcurrency);
        }
    }

    private void UpdateMaxConcurrency(int current)
    {
        int observed;
        do
        {
            observed = Volatile.Read(ref _maxConcurrency);
            if (current <= observed)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref _maxConcurrency, current, observed) != observed);
    }

    public sealed record RecordedIgdbRequest(
        HttpMethod Method,
        string Uri,
        string? Authorization,
        string? ClientId,
        string? Body);
}

internal sealed class IgdbStubHttpClientFactory(
    HttpMessageHandler handler,
    string baseAddress) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) =>
        new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri(baseAddress, UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(10)
        };
}

internal sealed class TestTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; private set; } =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public void Advance(TimeSpan amount) => UtcNow += amount;
}

internal sealed class CapturingLogger<T> : ILogger<T>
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
