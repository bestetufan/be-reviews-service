using ReviewService.Application.Exceptions;
using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Users;

/// <summary>
/// Changes the public handle. The value is validated before the cooldown so an
/// invalid name does not reveal when the account last changed it, and the
/// database's lower-case unique index remains the final authority on a race.
/// </summary>
public class UpdateUsernameHandler
{
    private readonly IUserRepository _userRepository;
    private readonly TimeProvider _timeProvider;

    public UpdateUsernameHandler(IUserRepository userRepository, TimeProvider timeProvider)
    {
        _userRepository = userRepository;
        _timeProvider = timeProvider;
    }

    public async Task<UserProfileViewModel> HandleAsync(
        long userId,
        UpdateUsernameModel model,
        CancellationToken ct)
    {
        var username = model.Username.Trim();

        var validation = UsernamePolicy.Validate(username);
        if (validation is not null)
        {
            throw new InvalidUsernameException(validation);
        }

        var user = await _userRepository.GetByIdAsync(userId, ct);

        // Submitting the current handle unchanged is a successful no-op and must
        // not start the cooldown or rotate the timestamp.
        if (string.Equals(user.Username, username, StringComparison.Ordinal))
        {
            return user.ToProfileViewModel();
        }

        var now = _timeProvider.GetUtcNow();

        if (user.UsernameChangedAt is { } lastChanged)
        {
            var availableAt = lastChanged.AddDays(UsernamePolicy.CooldownDays);

            if (now < availableAt)
            {
                var remainingDays = Math.Max(1, (int)Math.Ceiling((availableAt - now).TotalDays));
                throw new UsernameChangeCooldownException(
                    $"Username can be changed once every {UsernamePolicy.CooldownDays} days. Days remaining: {remainingDays}.");
            }
        }

        var updated = await _userRepository.UpdateUsernameAsync(userId, username, now, ct);

        return updated.ToProfileViewModel();
    }
}
