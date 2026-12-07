using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Models;

namespace ReviewService.Application.Users;

public class UpdateUserRoleHandler
{
    private readonly IUserRepository _userRepository;

    public UpdateUserRoleHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task HandleAsync(long userId, long currentUserId, UserRoleUpdateModel model, CancellationToken ct)
    {
        if (!UserRole.IsValid(model.Role))
        {
            throw new RoleChangeNotAllowedException(
                $"A role has to be either {UserRole.User} or {UserRole.Admin}.");
        }

        if (userId == currentUserId && model.Role != UserRole.Admin)
        {
            // Without this the last administrator could lock the admin screen for
            // everyone, including themselves.
            throw new RoleChangeNotAllowedException("You cannot take away your own administrator role.");
        }

        await _userRepository.UpdateRoleAsync(userId, model.Role, ct);
    }
}
