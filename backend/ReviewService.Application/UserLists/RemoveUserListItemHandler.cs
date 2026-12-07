using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.UserLists;

public class RemoveUserListItemHandler
{
    private readonly IUserListRepository _userListRepository;

    public RemoveUserListItemHandler(IUserListRepository userListRepository)
    {
        _userListRepository = userListRepository;
    }

    public async Task HandleAsync(long listId, long userId, long itemId, CancellationToken ct)
    {
        UserList list = await _userListRepository.GetByIdAsync(listId, ct)
            ?? throw new EntityNotFoundException($"No record found with id {listId}");

        // Unlike the idempotent delete of the whole list, a removal from a list
        // the caller does not own is a 404: the write must not fall through to
        // someone else's rows.
        if (list.UserId != userId)
        {
            throw new EntityNotFoundException($"No record found with id {listId}");
        }

        UserListItem? entry = await _userListRepository.GetItemAsync(listId, itemId, ct);

        // Removing an item that is not on the list is already the requested
        // state, so it answers 204 like an actual removal.
        if (entry is null)
        {
            return;
        }

        await _userListRepository.DeleteItemAsync(entry, ct);
    }
}
