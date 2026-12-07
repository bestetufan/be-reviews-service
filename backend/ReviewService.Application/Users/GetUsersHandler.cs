using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Users;

public class GetUsersHandler
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 50;

    private readonly IUserRepository _userRepository;

    public GetUsersHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserPageViewModel> HandleAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var effectivePage = Math.Max(page, 1);
        var effectivePageSize = pageSize <= 0
            ? DefaultPageSize
            : Math.Min(pageSize, MaxPageSize);

        var result = await _userRepository.SearchPageAsync(
            search,
            effectivePage,
            effectivePageSize,
            ct);

        return new UserPageViewModel
        {
            Items = result.Users.Select(q => q.ToViewModel()).ToArray(),
            TotalCount = result.TotalCount,
            Page = effectivePage,
            PageSize = effectivePageSize
        };
    }
}
