using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using ReviewService.Application.Services;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// Real transport. Every message opens its own connection, which keeps the
/// sender stateless and safe as a singleton; the background dispatcher sends one
/// message at a time, so the cost stays negligible. An empty username means the
/// server does not want authentication — that is how Mailpit runs locally.
/// </summary>
public sealed class MailKitEmailSender : IEmailSender
{
    private readonly SmtpSettings _settings;

    public MailKitEmailSender(IOptions<SmtpSettings> settings)
    {
        _settings = settings.Value;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        if (!_settings.IsConfigured)
        {
            throw new InvalidOperationException(
                "SMTP is not configured: set Smtp:Host and Smtp:FromAddress.");
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            _settings.Host,
            _settings.Port,
            _settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable,
            ct);

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            await client.AuthenticateAsync(
                _settings.Username,
                _settings.Password ?? string.Empty,
                ct);
        }

        await client.SendAsync(message, ct);
        await client.DisconnectAsync(quit: true, ct);
    }
}
