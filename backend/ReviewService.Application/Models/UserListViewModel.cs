namespace ReviewService.Application.Models;

/// <summary>
/// A user-defined list with its entries. The profile page shows the entries as
/// poster previews, and the list page renders them in full, so one read model
/// serves both without a second request per list.
/// </summary>
public class UserListViewModel
{
    public long Id { get; init; }

    public required string Name { get; init; }

    public long UserId { get; init; }

    /// <summary>The owner's display name; filled by the read handlers.</summary>
    public string? Username { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public IReadOnlyCollection<UserListItemViewModel> Items { get; init; } =
        Array.Empty<UserListItemViewModel>();

    public int ItemCount => Items.Count;
}
