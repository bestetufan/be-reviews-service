using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Users;

/// <summary>
/// Reads another account's public profile. The use case goes through the same
/// repository as the owner's own profile, but maps to a model without the
/// e-mail address.
/// </summary>
public class GetPublicUserProfileHandler
{
    private readonly IUserRepository _userRepository;

    public GetPublicUserProfileHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<PublicUserProfileViewModel> HandleAsync(long userId, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);

        return user.ToPublicProfileViewModel();
    }

    /// <summary>
    /// Public profile URLs are built from the username, so the same read model
    /// is also reachable without knowing the numeric id.
    /// </summary>
    public async Task<PublicUserProfileViewModel> HandleByUsernameAsync(
        string username,
        CancellationToken ct)
    {
        var user = await _userRepository.FindByUsernameAsync(username.Trim(), ct);

        if (user is null)
        {
            throw new EntityNotFoundException($"No record found with username {username}");
        }

        return user.ToPublicProfileViewModel();
    }
}
