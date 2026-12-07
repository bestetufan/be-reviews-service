using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class WatchlistMapping
{
    public static WatchlistViewModel ToViewModel(
        this Watchlist watchlist,
        ItemRatingSummary? rating = null) => new()
    {
        Id = watchlist.Id,
        UserId = watchlist.UserId,
        ItemId = watchlist.ItemId,
        CreatedAt = watchlist.CreatedAt,
        Item = new WatchlistItemViewModel
        {
            Name = watchlist.Item!.Name,
            Description = watchlist.Item.Description,
            ReleaseDate = watchlist.Item.ReleaseDate,
            ImageUrl = watchlist.Item.ImageUrl,
            CategoryId = watchlist.Item.CategoryId,
            CategoryName = watchlist.Item.Category?.Name ?? string.Empty,
            AverageRating = rating?.AverageRating ?? 0,
            ReviewCount = rating?.ReviewCount ?? 0
        }
    };
}
