using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IUserListRepository
{
    /// <summary>
    /// Returns the owner's lists with their entries and each entry's item, so
    /// the read models can be mapped without a second query per list.
    /// </summary>
    Task<IReadOnlyCollection<UserList>> GetByUserIdAsync(long userId, CancellationToken ct);

    /// <summary>
    /// Returns the list with its entries, or <c>null</c> when no row matches.
    /// The "not found" decision and the ownership scope belong to the use case.
    /// </summary>
    Task<UserList?> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// Answers whether the owner already has a list with this name. A rename
    /// passes its own id as <paramref name="excludeId"/>, so keeping the current
    /// name is not a clash with itself.
    /// </summary>
    Task<bool> AnyByNameAsync(long userId, string name, long? excludeId, CancellationToken ct);

    Task<UserListItem?> GetItemAsync(long listId, long itemId, CancellationToken ct);

    Task<long> AddAsync(UserList list, CancellationToken ct);

    Task AddItemAsync(UserListItem item, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task DeleteAsync(UserList list, CancellationToken ct);

    Task DeleteItemAsync(UserListItem item, CancellationToken ct);
}
