namespace ReviewService.Application.Models;

/// <summary>
/// One page of the admin user list. The total count lets the screen render the
/// page links without loading every account.
/// </summary>
public class UserPageViewModel
{
    public required IReadOnlyCollection<UserViewModel> Items { get; init; }

    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }
}
