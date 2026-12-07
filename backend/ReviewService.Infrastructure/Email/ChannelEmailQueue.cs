using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReviewService.Application.Services;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// In-process hand-off between a request and the background dispatcher. Bounded
/// on purpose: a stalled mail server must not grow an unbounded queue, and a
/// dropped notification is better than a request that blocks.
/// </summary>
public sealed class ChannelEmailQueue : IEmailQueue
{
    private const int Capacity = 100;

    private readonly Channel<EmailMessage> _channel;
    private readonly ILogger<ChannelEmailQueue> _logger;

    public ChannelEmailQueue(ILogger<ChannelEmailQueue>? logger = null)
    {
        _logger = logger ?? NullLogger<ChannelEmailQueue>.Instance;
        _channel = Channel.CreateBounded<EmailMessage>(
            new BoundedChannelOptions(Capacity)
            {
                FullMode = BoundedChannelFullMode.DropWrite,
                SingleReader = true
            },
            message => _logger.LogWarning(
                "Email queue is full; mail dropped. Flow={Flow}, Capacity={Capacity}",
                message.Flow,
                Capacity));
    }

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct) =>
        _channel.Writer.WriteAsync(message, ct);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
