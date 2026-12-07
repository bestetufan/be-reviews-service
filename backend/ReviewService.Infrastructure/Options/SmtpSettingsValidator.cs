using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ReviewService.Infrastructure.Options;

/// <summary>
/// Rejects an unusable <c>Smtp</c> section at startup. Every failure names the
/// setting it is about, because the operator reads it in the host log and has no
/// request to correlate it with.
/// </summary>
/// <remarks>
/// Development keeps its console fallback: when neither the host nor the from
/// address is set, the dispatcher prints the mail instead of sending it, and the
/// stack must still start. Every other environment, and any Development run with
/// a partial section, has to be complete.
/// </remarks>
public sealed class SmtpSettingsValidator : IValidateOptions<SmtpSettings>
{
    private readonly bool _allowUnconfigured;

    public SmtpSettingsValidator(IHostEnvironment environment)
    {
        _allowUnconfigured = environment.IsDevelopment();
    }

    public ValidateOptionsResult Validate(string? name, SmtpSettings options)
    {
        var failures = new List<string>();

        var unconfigured =
            string.IsNullOrWhiteSpace(options.Host) &&
            string.IsNullOrWhiteSpace(options.FromAddress);

        if (!(_allowUnconfigured && unconfigured))
        {
            if (string.IsNullOrWhiteSpace(options.Host))
            {
                failures.Add("Smtp:Host is required.");
            }

            if (string.IsNullOrWhiteSpace(options.FromAddress))
            {
                failures.Add("Smtp:FromAddress is required.");
            }
            else if (!IsPlainEmailAddress(options.FromAddress))
            {
                failures.Add("Smtp:FromAddress must be a valid email address.");
            }
        }

        if (options.Port is < 1 or > 65535)
        {
            failures.Add("Smtp:Port must be between 1 and 65535.");
        }

        // Authentication needs both halves; a username alone would connect and
        // then fail with a less specific error from the server.
        if (!string.IsNullOrWhiteSpace(options.Username) &&
            string.IsNullOrWhiteSpace(options.Password))
        {
            failures.Add("Smtp:Password is required when Smtp:Username is set.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    /// <summary>
    /// Accepts a bare address only. A display-name form such as
    /// <c>Review Service &lt;no-reply@example.test&gt;</c> parses but would be
    /// used as the address itself, so it is rejected here.
    /// </summary>
    private static bool IsPlainEmailAddress(string value) =>
        MailAddress.TryCreate(value, out var address) &&
        string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase);
}
