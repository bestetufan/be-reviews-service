using System.Net;
using Microsoft.Extensions.Options;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

/// <summary>
/// Exchanges a reset token for a new password. The token is consumed and the
/// password stored in one transaction, and the security stamp is rotated so
/// every access and refresh token issued before the reset stops working.
/// </summary>
public class ResetPasswordHandler
{
    private readonly IPasswordResetRepository _passwordResetRepository;
    private readonly IPasswordService _passwordService;
    private readonly IEmailQueue _emailQueue;
    private readonly TimeProvider _timeProvider;
    private readonly FrontendOptions _frontendOptions;

    public ResetPasswordHandler(
        IPasswordResetRepository passwordResetRepository,
        IPasswordService passwordService,
        IEmailQueue emailQueue,
        TimeProvider timeProvider,
        IOptions<FrontendOptions> frontendOptions)
    {
        _passwordResetRepository = passwordResetRepository;
        _passwordService = passwordService;
        _emailQueue = emailQueue;
        _timeProvider = timeProvider;
        _frontendOptions = frontendOptions.Value;
    }

    public async Task HandleAsync(string token, string newPassword, CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // Hashing before the token check costs the same either way and keeps the
        // response time of a valid and an invalid token close together.
        var completed = await _passwordResetRepository.ResetPasswordAsync(
            PasswordResetTokenGenerator.Hash(token.Trim()),
            _passwordService.Hash(newPassword),
            Guid.NewGuid().ToString("N"),
            now,
            ct);

        if (completed is null)
        {
            throw new InvalidPasswordResetTokenException();
        }

        await _emailQueue.EnqueueAsync(
            new EmailMessage(
                completed.Email,
                "Your password was changed",
                BuildNotificationBody(completed.Username),
                EmailFlow.PasswordChanged),
            ct);
    }

    private string BuildNotificationBody(string username)
    {
        var loginLink = $"{_frontendOptions.BaseUrl.TrimEnd('/')}/login";

        return $"""
            <p>Hi {WebUtility.HtmlEncode(username)},</p>
            <p>The password of your account was changed. Every device that was signed in has been signed out.</p>
            <p>If this was not you, reset your password again immediately from <a href="{WebUtility.HtmlEncode(loginLink)}">the sign-in page</a> and contact the administrator.</p>
            """;
    }
}
