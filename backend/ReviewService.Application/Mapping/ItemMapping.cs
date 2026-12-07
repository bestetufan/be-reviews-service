using ReviewService.Domain.Entities;
using ReviewService.Application.Models;

namespace ReviewService.Application.Mapping;

public static class ItemMapping
{
    public static ItemViewModel ToViewModel(this Item item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Description = item.Description,
        ReleaseDate = item.ReleaseDate,
        ImageUrl = item.ImageUrl,
        Genres = item.ItemGenres
            .OrderBy(q => q.Position)
            .Select(q => q.Genre?.Name ?? string.Empty)
            .Where(name => name.Length > 0)
            .ToArray(),
        CategoryId = item.CategoryId,
        CategoryName = item.Category!.Name
    };

    // The search projection carries the same fields the listing returns, so the
    // response of GET /items keeps one shape whether a term is present or not.
    public static ItemViewModel ToViewModel(this ItemSearchResult item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Description = item.Description,
        ReleaseDate = item.ReleaseDate,
        ImageUrl = item.ImageUrl,
        Genres = item.Genres,
        CategoryId = item.CategoryId,
        CategoryName = item.CategoryName ?? string.Empty
    };

    public static ItemSummaryViewModel ToSummaryViewModel(this ItemSearchResult item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Description = item.Description
    };

    public static ItemOptionViewModel ToOptionViewModel(this ItemOptionResult item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        CategoryName = item.CategoryName
    };

    /// <summary>
    /// Copies the review aggregate onto the read models. A missing summary
    /// means "no reviews", which the defaults (0 / 0) already express.
    /// </summary>
    public static void ApplyRatings(
        this IReadOnlyCollection<ItemViewModel> items,
        IReadOnlyCollection<ItemRatingSummary> summaries)
    {
        if (items.Count == 0 || summaries.Count == 0)
        {
            return;
        }

        var byItem = summaries.ToDictionary(summary => summary.ItemId);

        foreach (var item in items)
        {
            if (byItem.TryGetValue(item.Id, out var summary))
            {
                item.AverageRating = summary.AverageRating;
                item.ReviewCount = summary.ReviewCount;
            }
        }
    }
}
