using ReviewService.Application.Exceptions;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

/// <summary>
/// Exchanges an activation token for a confirmed address. The token is consumed
/// and <see cref="Domain.Entities.User.IsEmailConfirmed"/> is set in one
/// transaction, so two concurrent clicks cannot both succeed.
/// </summary>
public class VerifyEmailHandler
{
    private readonly IEmailVerificationRepository _verificationRepository;
    private readonly TimeProvider _timeProvider;

    public VerifyEmailHandler(
        IEmailVerificationRepository verificationRepository,
        TimeProvider timeProvider)
    {
        _verificationRepository = verificationRepository;
        _timeProvider = timeProvider;
    }

    public async Task HandleAsync(string token, CancellationToken ct)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var completed = await _verificationRepository.ConfirmAsync(
            SecureTokenGenerator.Hash(token.Trim()),
            now,
            ct);

        if (completed is null)
        {
            throw new InvalidEmailVerificationTokenException();
        }
    }
}
