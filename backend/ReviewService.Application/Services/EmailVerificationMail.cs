using System.Net;

namespace ReviewService.Application.Services;

/// <summary>
/// The activation mail. The link points at the Next.js application, which reads
/// the token and posts it back to the API, so the token never has to be visible
/// in the API's own address space.
/// </summary>
public static class EmailVerificationMail
{
    public const string Subject = "Confirm your email address";

    public static string BuildBody(
        string username,
        string token,
        string frontendBaseUrl,
        int lifetimeMinutes)
    {
        var link =
            $"{frontendBaseUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(token)}";

        // Every value that can carry user input is encoded before it reaches the
        // HTML, so a username like "<script>" stays text.
        return $"""
            <p>Hi {WebUtility.HtmlEncode(username)},</p>
            <p>Confirm your email address to finish setting up your account. The link below is valid for {lifetimeMinutes} minutes and can be used once.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Confirm my email address</a></p>
            <p>If you did not create this account, you can ignore this email.</p>
            """;
    }
}
