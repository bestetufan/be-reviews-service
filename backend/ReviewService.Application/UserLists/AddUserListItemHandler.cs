using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.UserLists;

public class AddUserListItemHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IItemRepository _itemRepository;
    private readonly IUserListRepository _userListRepository;

    public AddUserListItemHandler(
        TimeProvider timeProvider,
        IItemRepository itemRepository,
        IUserListRepository userListRepository)
    {
        _timeProvider = timeProvider;
        _itemRepository = itemRepository;
        _userListRepository = userListRepository;
    }

    public async Task HandleAsync(long listId, long userId, long itemId, CancellationToken ct)
    {
        // Ownership is reported as a missing list, so an outsider cannot probe
        // which list ids exist.
        UserList list = await _userListRepository.GetByIdAsync(listId, ct)
            ?? throw new EntityNotFoundException($"No record found with id {listId}");

        if (list.UserId != userId)
        {
            throw new EntityNotFoundException($"No record found with id {listId}");
        }

        if (await _itemRepository.GetByIdAsync(itemId, ct) is null)
        {
            throw new EntityNotFoundException($"No record found with id {itemId}");
        }

        if (await _userListRepository.GetItemAsync(listId, itemId, ct) is not null)
        {
            throw new UserListItemExistsException("That item is already on the list");
        }

        var entry = new UserListItem
        {
            UserListId = listId,
            ItemId = itemId,
            CreatedAt = _timeProvider.GetUtcNow()
        };

        await _userListRepository.AddItemAsync(entry, ct);
    }
}
