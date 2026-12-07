namespace ReviewService.Infrastructure.Images;

/// <summary>
/// The process-wide limit Hardcover publishes: sixty requests per minute and a
/// query depth of three. The application stays below the request limit by
/// allowing fifty starts in any sixty-second window and four requests in flight
/// at once, shared by every user.
/// </summary>
public sealed class HardcoverRequestLimiter : IDisposable
{
    public const int MaxRequestsPerMinute = 50;

    public const int MaxConcurrentRequests = 4;

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _rateGate = new(1, 1);
    private readonly SemaphoreSlim _concurrencyGate =
        new(MaxConcurrentRequests, MaxConcurrentRequests);
    private readonly Queue<long> _starts = new();
    private readonly TimeProvider _timeProvider;

    public HardcoverRequestLimiter(TimeProvider timeProvider)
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

                if (_starts.Count < MaxRequestsPerMinute)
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

            await Task.Delay(delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1), ct);
        }
    }

    public void Dispose()
    {
        _rateGate.Dispose();
        _concurrencyGate.Dispose();
    }
}
