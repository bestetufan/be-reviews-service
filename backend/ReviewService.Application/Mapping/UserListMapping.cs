using ReviewService.Application.Models;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Mapping;

public static class UserListMapping
{
    public static UserListViewModel ToViewModel(
        this UserList list,
        IReadOnlyDictionary<long, ItemRatingSummary> ratings) => new()
    {
        Id = list.Id,
        Name = list.Name,
        UserId = list.UserId,
        Username = list.User?.Username,
        CreatedAt = list.CreatedAt,
        UpdatedAt = list.UpdatedAt,
        Items = list.Items
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Select(item => item.ToViewModel(
                ratings.TryGetValue(item.ItemId, out var summary) ? summary : null))
            .ToArray()
    };

    public static UserListItemViewModel ToViewModel(
        this UserListItem listItem,
        ItemRatingSummary? rating = null) => new()
    {
        Id = listItem.Id,
        ItemId = listItem.ItemId,
        CreatedAt = listItem.CreatedAt,
        Name = listItem.Item!.Name,
        Description = listItem.Item.Description,
        ReleaseDate = listItem.Item.ReleaseDate,
        ImageUrl = listItem.Item.ImageUrl,
        CategoryId = listItem.Item.CategoryId,
        CategoryName = listItem.Item.Category?.Name ?? string.Empty,
        AverageRating = rating?.AverageRating ?? 0,
        ReviewCount = rating?.ReviewCount ?? 0
    };
}
