using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.UserLists;

public class CreateUserListHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IUserListRepository _userListRepository;

    public CreateUserListHandler(
        TimeProvider timeProvider,
        IUserListRepository userListRepository)
    {
        _timeProvider = timeProvider;
        _userListRepository = userListRepository;
    }

    public async Task<UserListViewModel> HandleAsync(
        long userId,
        UserListCreateModel model,
        CancellationToken ct)
    {
        var name = model.Name.Trim();

        // The name is unique per owner, not globally: another user may already
        // have a list called "Favorites". A rename ignores the list's own row.
        if (await _userListRepository.AnyByNameAsync(userId, name, excludeId: null, ct))
        {
            throw new UserListExistsException("You already have a list with that name");
        }

        var newList = new UserList
        {
            Name = name,
            CreatedAt = _timeProvider.GetUtcNow(),
            UserId = userId
        };

        var id = await _userListRepository.AddAsync(newList, ct);

        return new UserListViewModel
        {
            Id = id,
            Name = newList.Name,
            UserId = newList.UserId,
            CreatedAt = newList.CreatedAt,
            UpdatedAt = newList.UpdatedAt
        };
    }
}
