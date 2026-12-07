using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.UserLists;

public class DeleteUserListHandler
{
    private readonly IUserListRepository _userListRepository;

    public DeleteUserListHandler(IUserListRepository userListRepository)
    {
        _userListRepository = userListRepository;
    }

    public async Task HandleAsync(long id, long userId, CancellationToken ct)
    {
        UserList? list = await _userListRepository.GetByIdAsync(id, ct);

        // DELETE is idempotent: the caller's intent (no list of theirs is left
        // with this id) already holds, whether the row is missing or belongs to
        // someone else. It answers 204 instead of revealing the row with 404/403.
        if (list is null || list.UserId != userId)
        {
            return;
        }

        await _userListRepository.DeleteAsync(list, ct);
    }
}
