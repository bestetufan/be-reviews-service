using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

/// <summary>
/// Sends the activation link again. The request path only normalizes the address
/// and hands it to the background queue, so a known and an unknown address are
/// indistinguishable in time and the endpoint never touches the database.
/// </summary>
/// <remarks>
/// <see cref="ProcessAsync"/> runs the actual work for the worker: the hourly
/// budget, the lookup, the token and the mail. An address that is already
/// confirmed is silently skipped, because there is nothing left to activate.
/// </remarks>
public class ResendEmailVerificationHandler
{
    public const string ResponseMessage =
        "If an account exists for that email address, a confirmation link has been sent.";

    private const int BudgetWindowMinutes = 60;

    private readonly IEmailVerificationRequestQueue _requestQueue;
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationRepository _verificationRepository;
    private readonly IEmailQueue _emailQueue;
    private readonly TimeProvider _timeProvider;
    private readonly EmailVerificationOptions _options;
    private readonly FrontendOptions _frontendOptions;
    private readonly ILogger<ResendEmailVerificationHandler> _logger;

    public ResendEmailVerificationHandler(
        IEmailVerificationRequestQueue requestQueue,
        IUserRepository userRepository,
        IEmailVerificationRepository verificationRepository,
        IEmailQueue emailQueue,
        TimeProvider timeProvider,
        IOptions<EmailVerificationOptions> options,
        IOptions<FrontendOptions> frontendOptions,
        ILogger<ResendEmailVerificationHandler>? logger = null)
    {
        _requestQueue = requestQueue;
        _userRepository = userRepository;
        _verificationRepository = verificationRepository;
        _emailQueue = emailQueue;
        _timeProvider = timeProvider;
        _options = options.Value;
        _frontendOptions = frontendOptions.Value;
        _logger = logger ?? NullLogger<ResendEmailVerificationHandler>.Instance;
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
        var recentRequests = await _verificationRepository.CountIssuedSinceAsync(
            normalizedEmail,
            nowOffset.AddMinutes(-BudgetWindowMinutes),
            ct);

        if (recentRequests >= _options.EmailHourlyLimit)
        {
            _logger.LogInformation(
                "Email budget exceeded for {Flow}; mail not sent. Recipient={RecipientHash}, Limit={Limit} per {WindowMinutes} min",
                EmailFlow.EmailVerification,
                EmailRecipientHash.Of(normalizedEmail),
                _options.EmailHourlyLimit,
                BudgetWindowMinutes);
            return;
        }

        var user = await _userRepository.FindByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsEmailConfirmed)
        {
            return;
        }

        var token = SecureTokenGenerator.CreateToken();

        await _verificationRepository.CreateAsync(
            user.Id,
            SecureTokenGenerator.Hash(token),
            nowOffset,
            now.AddMinutes(_options.TokenLifetimeMinutes),
            ct);

        await _emailQueue.EnqueueAsync(
            new EmailMessage(
                user.Email,
                EmailVerificationMail.Subject,
                EmailVerificationMail.BuildBody(
                    user.Username,
                    token,
                    _frontendOptions.BaseUrl,
                    _options.TokenLifetimeMinutes),
                EmailFlow.EmailVerification),
            ct);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
