namespace ReviewService.Application.Services;

/// <summary>
/// Transport for outgoing mail. Implementations must never log the body: a
/// password reset body contains a usable link.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct);
}
