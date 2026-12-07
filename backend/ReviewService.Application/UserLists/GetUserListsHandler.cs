using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.UserLists;

public class GetUserListsHandler
{
    private readonly IUserListRepository _userListRepository;
    private readonly IReviewRepository _reviewRepository;

    public GetUserListsHandler(
        IUserListRepository userListRepository,
        IReviewRepository reviewRepository)
    {
        _userListRepository = userListRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<UserListViewModel>> HandleAsync(
        long userId,
        CancellationToken ct)
    {
        IReadOnlyCollection<UserList> lists =
            await _userListRepository.GetByUserIdAsync(userId, ct);

        var itemIds = lists
            .SelectMany(list => list.Items)
            .Select(item => item.ItemId)
            .Distinct()
            .ToArray();

        IReadOnlyCollection<ItemRatingSummary> summaries =
            await _reviewRepository.GetRatingSummariesAsync(itemIds, ct);

        var ratings = summaries.ToDictionary(summary => summary.ItemId);

        return lists
            .Select(list => list.ToViewModel(ratings))
            .ToArray();
    }
}
