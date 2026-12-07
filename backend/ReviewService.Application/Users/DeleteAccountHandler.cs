using Microsoft.Extensions.Logging;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Domain.Exceptions;
using ReviewService.Domain.Models;

namespace ReviewService.Application.Users;

/// <summary>
/// Deletes an account by anonymizing it instead of removing the row: the
/// reviews it wrote stay and keep their author, so their own and other users'
/// content is not pulled away. The password is only asked for on the
/// self-service path; the administrator endpoint is already guarded by its role.
/// </summary>
public class DeleteAccountHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordService _passwordService;
    private readonly IProfileImageStorage _profileImageStorage;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DeleteAccountHandler> _logger;

    public DeleteAccountHandler(
        IUserRepository userRepository,
        IPasswordService passwordService,
        IProfileImageStorage profileImageStorage,
        TimeProvider timeProvider,
        ILogger<DeleteAccountHandler> logger)
    {
        _userRepository = userRepository;
        _passwordService = passwordService;
        _profileImageStorage = profileImageStorage;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// The owner removes their own account. The password proves the caller is
    /// the owner even when the access token is stolen.
    /// </summary>
    public Task HandleSelfAsync(long userId, string password, CancellationToken ct) =>
        DeleteAsync(userId, userId, password, ct);

    /// <summary>
    /// An administrator removes another account. The endpoint already requires
    /// the administrator role; the self-deletion guard lives in the shared core.
    /// </summary>
    public Task HandleByAdminAsync(long actingUserId, long userId, CancellationToken ct) =>
        DeleteAsync(actingUserId, userId, password: null, ct);

    private async Task DeleteAsync(
        long actingUserId,
        long userId,
        string? password,
        CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);

        // A wrong password is answered exactly like a failed sign-in, and the
        // tombstone is never written.
        if (password is not null && !_passwordService.Verify(password, user.PasswordHash))
        {
            throw new InvalidUsernameOrPasswordException();
        }

        // The rule is enforced here as well as at the endpoint, so a caller that
        // reaches the handler directly cannot remove the administrator account
        // it is signed in with. It also keeps the last administrator from
        // locking the admin screen for everyone.
        if (actingUserId == userId && user.Role == UserRole.Admin)
        {
            throw new AccountDeletionNotAllowedException(
                "An administrator cannot delete their own account.");
        }

        var deletedAt = _timeProvider.GetUtcNow();

        var imageUrl = await _userRepository.DeleteAccountAsync(userId, deletedAt, ct);
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            try
            {
                await _profileImageStorage.DeleteAsync(imageUrl, ct);
            }
            catch (Exception)
            {
                _logger.LogWarning("Could not delete a stored profile photo.");
            }
        }

        // The log names the two ids and the instant, never the address, the
        // handle or the password material.
        _logger.LogInformation(
            "Account {DeletedUserId} was deleted by {ActingUserId} at {DeletedAt:o}.",
            userId,
            actingUserId,
            deletedAt);
    }
}
