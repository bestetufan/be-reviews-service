using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Users;

/// <summary>
/// Finds accounts by username for the site search. Only the public profile shape
/// leaves this use case, so the e-mail address and the password material never
/// reach the browser.
/// </summary>
public class SearchUsersHandler
{
    public const int DefaultLimit = 5;

    public const int MaxLimit = 20;

    private readonly IUserRepository _userRepository;

    public SearchUsersHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<IReadOnlyCollection<PublicUserProfileViewModel>> HandleAsync(
        string? search, int limit, CancellationToken ct)
    {
        // An empty term would match every account; the search box only asks for
        // people while it carries something.
        if (string.IsNullOrWhiteSpace(search))
        {
            return [];
        }

        var effectiveLimit = limit <= 0 ? DefaultLimit : Math.Min(limit, MaxLimit);

        var users = await _userRepository.SearchByUsernameAsync(
            search.Trim(), effectiveLimit, ct);

        return users.Select(user => user.ToPublicProfileViewModel()).ToArray();
    }
}
