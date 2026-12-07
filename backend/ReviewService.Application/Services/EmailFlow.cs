namespace ReviewService.Application.Services;

/// <summary>Stable flow names used when an email is logged.</summary>
public static class EmailFlow
{
    public const string PasswordReset = "PasswordReset";
    public const string EmailVerification = "EmailVerification";
    public const string PasswordChanged = "PasswordChanged";
    public const string Unknown = "Unknown";
}
