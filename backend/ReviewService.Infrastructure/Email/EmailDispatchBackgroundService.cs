using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Services;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// Delivers queued mail one message at a time. A delivery is logged with the
/// masked recipient, the subject and the server; a failure keeps the exception
/// and adds the server. Neither log may carry the body, the credentials or the
/// full address: a reset mail contains a working link.
/// </summary>
public sealed class EmailDispatchBackgroundService : BackgroundService
{
    private readonly ChannelEmailQueue _queue;
    private readonly IEmailSender _sender;
    private readonly SmtpSettings _smtp;
    private readonly ILogger<EmailDispatchBackgroundService> _logger;

    public EmailDispatchBackgroundService(
        ChannelEmailQueue queue,
        IEmailSender sender,
        IOptions<SmtpSettings> smtp,
        ILogger<EmailDispatchBackgroundService> logger)
    {
        _queue = queue;
        _sender = sender;
        _smtp = smtp.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _sender.SendAsync(message.To, message.Subject, message.HtmlBody, stoppingToken);

                // The console sender is only selected when SMTP is absent, and
                // it already logs the mail itself; a second line would claim a
                // server that was never used.
                if (_smtp.IsConfigured)
                {
                    _logger.LogInformation(
                        "Email to {Recipient} with subject {Subject} sent through SMTP {SmtpHost}:{SmtpPort}.",
                        EmailRecipientMask.Mask(message.To),
                        message.Subject,
                        _smtp.Host,
                        _smtp.Port);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "An outgoing email could not be sent through SMTP {SmtpHost}:{SmtpPort}.",
                    _smtp.Host,
                    _smtp.Port);
            }
        }
    }
}
