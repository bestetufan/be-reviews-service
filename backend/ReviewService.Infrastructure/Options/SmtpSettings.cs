namespace ReviewService.Infrastructure.Options;

/// <summary>
/// SMTP settings. The host and the from address are what make mail possible; a
/// deployment supplies them (and the credentials) from its environment instead
/// of committing them. Development points at Mailpit on localhost, which needs
/// no authentication; a real deployment sets <see cref="Username"/> and
/// <see cref="Password"/> as secrets.
/// </summary>
public class SmtpSettings
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 1025;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public bool UseSsl { get; set; }

    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "Review Service";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}
