using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ReviewService.Application.Models;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

/// <summary>
/// Answers every request with the same outcome: whether the address belongs to
/// an account or not, the endpoint says "if it exists, we sent a link".
/// </summary>
/// <remarks>
/// The request path (<see cref="HandleAsync"/>) only normalizes the address and
/// hands it to the background queue, so the two cases are indistinguishable in
/// time and never touch the database. <see cref="ProcessAsync"/> runs the actual
/// work for the worker: the hourly budget, the lookup, the token and the mail.
/// </remarks>
public class ForgotPasswordHandler
{
    public const string ResponseMessage =
        "If an account exists for that email address, a reset link has been sent.";

    private const int BudgetWindowMinutes = 60;

    private readonly IPasswordResetRequestQueue _requestQueue;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetRepository _passwordResetRepository;
    private readonly IEmailQueue _emailQueue;
    private readonly TimeProvider _timeProvider;
    private readonly PasswordResetOptions _options;
    private readonly FrontendOptions _frontendOptions;
    private readonly ILogger<ForgotPasswordHandler> _logger;

    public ForgotPasswordHandler(
        IPasswordResetRequestQueue requestQueue,
        IUserRepository userRepository,
        IPasswordResetRepository passwordResetRepository,
        IEmailQueue emailQueue,
        TimeProvider timeProvider,
        IOptions<PasswordResetOptions> options,
        IOptions<FrontendOptions> frontendOptions,
        ILogger<ForgotPasswordHandler>? logger = null)
    {
        _requestQueue = requestQueue;
        _userRepository = userRepository;
        _passwordResetRepository = passwordResetRepository;
        _emailQueue = emailQueue;
        _timeProvider = timeProvider;
        _options = options.Value;
        _frontendOptions = frontendOptions.Value;
        _logger = logger ?? NullLogger<ForgotPasswordHandler>.Instance;
    }

    /// <summary>
    /// The whole request path: normalize and enqueue. Nothing here depends on
    /// whether the address has an account, so the response cannot leak it.
    /// </summary>
    public Task HandleAsync(string email, CancellationToken ct) =>
        _requestQueue.EnqueueAsync(NormalizeEmail(email), ct).AsTask();

    /// <summary>
    /// The background half. A request runs with a scope of its own, and the
    /// caller logs a failure without the address, the token or the link.
    /// </summary>
    public async Task ProcessAsync(string normalizedEmail, CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var nowOffset = new DateTimeOffset(now, TimeSpan.Zero);

        // The same query runs for a known and an unknown address. When the
        // hourly budget is spent the request silently stops here: sending one
        // more mail would reveal that the address has an account.
        var recentRequests = await _passwordResetRepository.CountIssuedSinceAsync(
            normalizedEmail,
            nowOffset.AddMinutes(-BudgetWindowMinutes),
            ct);

        if (recentRequests >= _options.EmailHourlyLimit)
        {
            _logger.LogInformation(
                "Email budget exceeded for {Flow}; mail not sent. Recipient={RecipientHash}, Limit={Limit} per {WindowMinutes} min",
                EmailFlow.PasswordReset,
                EmailRecipientHash.Of(normalizedEmail),
                _options.EmailHourlyLimit,
                BudgetWindowMinutes);
            return;
        }

        var user = await _userRepository.FindByEmailAsync(normalizedEmail, ct);

        if (user is null)
        {
            return;
        }

        var token = PasswordResetTokenGenerator.CreateToken();

        await _passwordResetRepository.CreateAsync(
            user.Id,
            PasswordResetTokenGenerator.Hash(token),
            nowOffset,
            now.AddMinutes(_options.TokenLifetimeMinutes),
            ct);

        await _emailQueue.EnqueueAsync(
            new EmailMessage(
                user.Email,
                "Reset your password",
                BuildResetBody(user.Username, token),
                EmailFlow.PasswordReset),
            ct);
    }

    private string BuildResetBody(string username, string token)
    {
        var link = $"{_frontendOptions.BaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

        // Every value that can carry user input is encoded before it reaches the
        // HTML, so a username like "<script>" stays text.
        return $"""
            <p>Hi {WebUtility.HtmlEncode(username)},</p>
            <p>We received a request to reset your password. The link below is valid for {_options.TokenLifetimeMinutes} minutes and can be used once.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Choose a new password</a></p>
            <p>If you did not ask for this, you can ignore this email.</p>
            """;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
