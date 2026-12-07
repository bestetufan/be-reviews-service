namespace ReviewService.Application.Options;

/// <summary>
/// How long an activation link stays usable and how many activation e-mails one
/// address may receive in an hour. Both are configuration values so a
/// deployment can tune them without a code change.
/// </summary>
public class EmailVerificationOptions
{
    public const string SectionName = "EmailVerification";

    public int TokenLifetimeMinutes { get; set; } = 1440;

    public int EmailHourlyLimit { get; set; } = 3;
}
