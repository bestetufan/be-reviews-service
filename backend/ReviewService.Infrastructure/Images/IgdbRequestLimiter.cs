namespace ReviewService.Infrastructure.Images;

/// <summary>
/// The process-wide limit IGDB publishes: four requests per second and at most
/// eight open requests. The application stays below both by allowing three
/// starts in any one-second window and four requests in flight at once.
/// </summary>
public sealed class IgdbRequestLimiter : IDisposable
{
    public const int MaxRequestsPerSecond = 3;

    public const int MaxConcurrentRequests = 4;

    private static readonly TimeSpan Window = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim _rateGate = new(1, 1);
    private readonly SemaphoreSlim _concurrencyGate =
        new(MaxConcurrentRequests, MaxConcurrentRequests);
    private readonly Queue<long> _starts = new();
    private readonly TimeProvider _timeProvider;

    public IgdbRequestLimiter(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Waits for a rate-limit slot and a concurrency slot. Every successful call
    /// must be paired with <see cref="Release"/>.
    /// </summary>
    public async Task WaitAsync(CancellationToken ct)
    {
        await WaitForRateSlotAsync(ct);
        await _concurrencyGate.WaitAsync(ct);
    }

    public void Release() => _concurrencyGate.Release();

    private async Task WaitForRateSlotAsync(CancellationToken ct)
    {
        while (true)
        {
            TimeSpan delay;

            await _rateGate.WaitAsync(ct);
            try
            {
                var now = _timeProvider.GetTimestamp();

                while (_starts.Count > 0 &&
                       _timeProvider.GetElapsedTime(_starts.Peek(), now) >= Window)
                {
                    _starts.Dequeue();
                }

                if (_starts.Count < MaxRequestsPerSecond)
                {
                    _starts.Enqueue(now);
                    return;
                }

                delay = Window - _timeProvider.GetElapsedTime(_starts.Peek(), now);
            }
            finally
            {
                _rateGate.Release();
            }

            await DelayAsync(
                delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1), ct);
        }
    }

    private async Task DelayAsync(TimeSpan delay, CancellationToken ct)
    {
        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        using var timer = _timeProvider.CreateTimer(
            static state => ((TaskCompletionSource)state!).TrySetResult(),
            completion,
            delay,
            Timeout.InfiniteTimeSpan);

        await completion.Task.WaitAsync(ct);
    }

    public void Dispose()
    {
        _rateGate.Dispose();
        _concurrencyGate.Dispose();
    }
}
