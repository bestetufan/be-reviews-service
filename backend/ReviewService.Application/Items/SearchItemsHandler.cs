using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

public class SearchItemsHandler
{
    /// <summary>
    /// The largest page a real search may return. The cap applies only while a
    /// term is present: the plain listing keeps the caller's page size, so a
    /// caller that asks for everything still gets it.
    /// </summary>
    public const int MaxSearchPageSize = 50;

    public const int DefaultSummaryLimit = 10;

    public const int MaxSummaryLimit = 20;

    private readonly IItemRepository _itemRepository;
    private readonly IReviewRepository _reviewRepository;

    public SearchItemsHandler(IItemRepository itemRepository, IReviewRepository reviewRepository)
    {
        _itemRepository = itemRepository;
        _reviewRepository = reviewRepository;
    }

    public async Task<IReadOnlyCollection<ItemViewModel>> HandleAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        int pageIndex,
        int pageSize, CancellationToken ct)
    {
        var effectivePageIndex = Math.Max(pageIndex, 1);
        var effectivePageSize = Math.Max(pageSize, 0);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Silent clamp: an oversized search page is answered with 50 rows
            // instead of an error, so callers cannot drain the catalogue with a
            // single listed search. The plain listing below is not clamped.
            effectivePageSize = Math.Min(effectivePageSize, MaxSearchPageSize);
        }

        IReadOnlyCollection<ItemSearchResult> results = await _itemRepository.SearchAsync(
            search,
            categoryId,
            genres,
            effectivePageIndex,
            effectivePageSize,
            ct);

        var items = results.Select(item => item.ToViewModel()).ToArray();

        if (items.Length > 0)
        {
            IReadOnlyCollection<ItemRatingSummary> summaries =
                await _reviewRepository.GetRatingSummariesAsync(
                    items.Select(item => item.Id).ToArray(),
                    ct);

            items.ApplyRatings(summaries);
        }

        return items;
    }

    /// <summary>
    /// The lean answer an agent tool needs: only id, name and description, with
    /// a smaller top-k than the HTTP listing. It runs through the same search
    /// and page cap, so the two surfaces cannot drift.
    /// </summary>
    public async Task<IReadOnlyCollection<ItemSummaryViewModel>> HandleSummariesAsync(
        string search,
        long? categoryId,
        string? genre,
        int limit, CancellationToken ct)
    {
        var effectiveLimit = limit <= 0 ? DefaultSummaryLimit : Math.Min(limit, MaxSummaryLimit);

        IReadOnlyCollection<string>? genres = string.IsNullOrWhiteSpace(genre)
            ? null
            : [genre];

        IReadOnlyCollection<ItemSearchResult> results = await _itemRepository.SearchAsync(
            search,
            categoryId,
            genres,
            pageIndex: 1,
            pageSize: effectiveLimit,
            ct);

        return results.Select(item => item.ToSummaryViewModel()).ToArray();
    }
}
