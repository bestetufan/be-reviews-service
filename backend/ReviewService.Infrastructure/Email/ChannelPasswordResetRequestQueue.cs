using System.Threading.Channels;
using ReviewService.Application.Services;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// In-process hand-off between the forgot-password endpoint and the worker that
/// does the real work. Bounded on purpose: a stalled database or a flood of
/// requests must not grow an unbounded queue, and dropping a reset request is
/// better than a request that blocks — the endpoint cannot report the drop
/// without revealing whether the address has an account.
/// </summary>
public sealed class ChannelPasswordResetRequestQueue : IPasswordResetRequestQueue
{
    public const int Capacity = 100;

    private readonly Channel<string> _channel = Channel.CreateBounded<string>(
        new BoundedChannelOptions(Capacity)
        {
            SingleReader = true
        });

    private readonly object _gate = new();

    private TaskCompletionSource _drained = CreateDrainedSource();
    private int _outstanding;

    /// <summary>
    /// Requests that were accepted and are not finished yet. Used by
    /// <see cref="WaitUntilDrainedAsync"/> and by the tests.
    /// </summary>
    public int Outstanding
    {
        get
        {
            lock (_gate)
            {
                return _outstanding;
            }
        }
    }

    public ValueTask EnqueueAsync(string normalizedEmail, CancellationToken ct)
    {
        lock (_gate)
        {
            // Counted before the write so the worker can never finish an item
            // before it is part of the total.
            _outstanding++;

            if (!_channel.Writer.TryWrite(normalizedEmail))
            {
                // Full queue: the request is dropped silently.
                _outstanding--;
                CompleteIfDrained();
            }
        }

        return ValueTask.CompletedTask;
    }

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);

    /// <summary>
    /// Called by the worker once it is done with one request, whether it
    /// succeeded or failed.
    /// </summary>
    public void MarkProcessed()
    {
        lock (_gate)
        {
            _outstanding--;
            CompleteIfDrained();
        }
    }

    /// <summary>
    /// Completes when every accepted request has been handled. The integration
    /// tests wait on this instead of pausing for a fixed time.
    /// </summary>
    public Task WaitUntilDrainedAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            return _outstanding == 0
                ? Task.CompletedTask
                : _drained.Task.WaitAsync(ct);
        }
    }

    private void CompleteIfDrained()
    {
        if (_outstanding > 0)
        {
            return;
        }

        var drained = _drained;
        _drained = CreateDrainedSource();
        drained.TrySetResult();
    }

    private static TaskCompletionSource CreateDrainedSource() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
