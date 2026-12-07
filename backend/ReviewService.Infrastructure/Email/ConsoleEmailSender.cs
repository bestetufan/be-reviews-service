using Microsoft.Extensions.Logging;
using ReviewService.Application.Services;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// Development transport used when no SMTP host is configured. Printing the mail
/// is the point: there is no mailbox on a developer machine, and the reset link
/// is the only way to finish the flow. The sender is never selected outside
/// Development, so the token cannot end up in a production log.
/// </summary>
public sealed class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;

    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        _logger.LogInformation(
            "Development email to {Recipient}: {Subject}{NewLine}{Body}",
            to,
            subject,
            Environment.NewLine,
            htmlBody);

        return Task.CompletedTask;
    }
}
