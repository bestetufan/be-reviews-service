using System.Runtime.CompilerServices;
using ReviewService.Application.Services;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Keeps the queued mail instead of handing it to a transport. Forgot-password
/// tests wait for the request worker to drain before reading messages.
/// </summary>
public sealed class RecordingEmailQueue : IEmailQueue
{
    private readonly List<EmailMessage> _messages = [];

    public IReadOnlyList<EmailMessage> Messages
    {
        get
        {
            lock (_messages)
            {
                return _messages.ToArray();
            }
        }
    }

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct)
    {
        lock (_messages)
        {
            _messages.Add(message);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Forgets every message recorded so far. A test that registers an account
    /// first receives the activation mail; clearing it lets the assertions count
    /// only the mail the scenario under test produces.
    /// </summary>
    public void Clear()
    {
        lock (_messages)
        {
            _messages.Clear();
        }
    }

    public async IAsyncEnumerable<EmailMessage> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken ct)
    {
        await Task.CompletedTask;
        yield break;
    }
}
