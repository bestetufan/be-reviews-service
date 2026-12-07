namespace ReviewService.Application.Options;

/// <summary>
/// How long a password reset link stays usable and how many reset e-mails one
/// address may receive in an hour. Both are configuration values so a
/// deployment can tune them without a code change.
/// </summary>
public class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public int TokenLifetimeMinutes { get; set; } = 30;

    public int EmailHourlyLimit { get; set; } = 3;
}
