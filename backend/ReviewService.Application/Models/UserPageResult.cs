using ReviewService.Domain.Entities;

namespace ReviewService.Application.Models;

/// <summary>
/// One page of the admin user list and the number of rows the same filter
/// matches. The two values come from one repository call, so the page and the
/// total cannot disagree when a row is written between two queries.
/// </summary>
public class UserPageResult
{
    public IReadOnlyCollection<User> Users { get; init; } = [];

    public int TotalCount { get; init; }
}
