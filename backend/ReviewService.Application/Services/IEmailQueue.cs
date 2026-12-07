namespace ReviewService.Application.Services;

/// <summary>
/// Hands an e-mail to a background dispatcher. The request that triggered the
/// mail returns without waiting for the SMTP round trip, so an unknown address
/// and a known one take the same time and a slow mail server cannot stall the
/// endpoint.
/// </summary>
public interface IEmailQueue
{
    ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct);
}
