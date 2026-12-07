using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Users;

public class GetCurrentUserHandler
{
    private readonly IUserRepository _userRepository;

    public GetCurrentUserHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserProfileViewModel> HandleAsync(long userId, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);

        return user.ToProfileViewModel();
    }
}
