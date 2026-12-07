using Microsoft.Extensions.Options;
using ReviewService.Application.Models;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Users;

/// <summary>
/// Creates the account unconfirmed and immediately mails the activation link.
/// The account exists from this moment on (the unique indexes apply), but the
/// sign-in refuses it until <see cref="VerifyEmailHandler"/> consumes the token.
/// </summary>
public class RegisterHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationRepository _verificationRepository;
    private readonly IEmailQueue _emailQueue;
    private readonly TimeProvider _timeProvider;
    private readonly EmailVerificationOptions _options;
    private readonly FrontendOptions _frontendOptions;

    public RegisterHandler(
        IUserRepository userRepository,
        IEmailVerificationRepository verificationRepository,
        IEmailQueue emailQueue,
        TimeProvider timeProvider,
        IOptions<EmailVerificationOptions> options,
        IOptions<FrontendOptions> frontendOptions)
    {
        _userRepository = userRepository;
        _verificationRepository = verificationRepository;
        _emailQueue = emailQueue;
        _timeProvider = timeProvider;
        _options = options.Value;
        _frontendOptions = frontendOptions.Value;
    }

    public async Task HandleAsync(RegisterViewModel model, CancellationToken ct)
    {
        var user = await _userRepository.RegisterAsync(
            model.Email, model.Password, ct);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var token = SecureTokenGenerator.CreateToken();

        await _verificationRepository.CreateAsync(
            user.Id,
            SecureTokenGenerator.Hash(token),
            new DateTimeOffset(now, TimeSpan.Zero),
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
}
