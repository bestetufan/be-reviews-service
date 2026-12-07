using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.UserLists;

public class UpdateUserListHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IUserListRepository _userListRepository;

    public UpdateUserListHandler(
        TimeProvider timeProvider,
        IUserListRepository userListRepository)
    {
        _timeProvider = timeProvider;
        _userListRepository = userListRepository;
    }

    public async Task HandleAsync(
        long id,
        long userId,
        UserListUpdateModel model,
        CancellationToken ct)
    {
        UserList list = await _userListRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        // A list owned by someone else is reported as missing, never as 403:
        // the response must not reveal that the list exists.
        if (list.UserId != userId)
        {
            throw new EntityNotFoundException($"No record found with id {id}");
        }

        var name = model.Name.Trim();

        if (await _userListRepository.AnyByNameAsync(userId, name, excludeId: id, ct))
        {
            throw new UserListExistsException("You already have a list with that name");
        }

        list.Name = name;
        list.UpdatedAt = _timeProvider.GetUtcNow();

        await _userListRepository.SaveChangesAsync(ct);
    }
}
