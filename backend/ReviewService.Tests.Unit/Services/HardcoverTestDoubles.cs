using System.Net;
using System.Text;

namespace ReviewService.Tests.Unit.Services;

/// <summary>
/// A handler that records every Hardcover request and answers from a fixture or
/// a supplied response. The real provider tests use it because the request body
/// is what distinguishes the search query from the editions query.
/// </summary>
internal sealed class HardcoverStubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, string?, int, HttpResponseMessage> _respond;
    private readonly object _requestsLock = new();
    private int _requestCount;
    private int _currentConcurrency;
    private int _maxConcurrency;

    public HardcoverStubHandler(
        Func<HttpRequestMessage, string?, int, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public List<RecordedHardcoverRequest> Requests { get; } = [];

    public TimeSpan Delay { get; init; }

    public int CallCount => Volatile.Read(ref _requestCount);

    public int MaxConcurrency => Volatile.Read(ref _maxConcurrency);

    public static HardcoverStubHandler Json(string body) =>
        new((_, _, _) => JsonResponse(body));

    public static HardcoverStubHandler Status(HttpStatusCode statusCode, string body = "") =>
        new((_, _, _) => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });

    public static HttpResponseMessage JsonResponse(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    /// <summary>
    /// Returns the search fixture for a search request and the editions fixture
    /// for any other request; the operation name is enough to tell them apart.
    /// </summary>
    public static HardcoverStubHandler Fixtures(string searchBody, string editionsBody) =>
        new((_, body, _) =>
            JsonResponse(body?.Contains("SearchBooks", StringComparison.Ordinal) == true
                ? searchBody
                : editionsBody));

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
            Requests.Add(new RecordedHardcoverRequest(
                request.Method,
                request.RequestUri!.ToString(),
                request.Headers.Authorization?.ToString(),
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

            return _respond(request, body, index);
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

    public sealed record RecordedHardcoverRequest(
        HttpMethod Method,
        string Uri,
        string? Authorization,
        string? Body);
}

internal static class HardcoverFixtures
{
    public static string Read(string name) =>
        File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "Fixtures",
            "hardcover",
            name));
}
