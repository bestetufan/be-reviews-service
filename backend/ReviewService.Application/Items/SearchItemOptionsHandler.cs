using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Items;

/// <summary>
/// Finds the items the administrator's picker offers. The form never loads the
/// catalogue: it asks for a handful of rows per term, so the query stays cheap
/// as the catalogue grows.
/// </summary>
public class SearchItemOptionsHandler
{
    /// <summary>
    /// A single character matches too much to be useful, so the picker shows
    /// nothing until the term narrows the list.
    /// </summary>
    public const int MinimumTermLength = 2;

    public const int DefaultLimit = 20;

    public const int MaxLimit = 50;

    private readonly IItemRepository _itemRepository;

    public SearchItemOptionsHandler(IItemRepository itemRepository)
    {
        _itemRepository = itemRepository;
    }

    public async Task<IReadOnlyCollection<ItemOptionViewModel>> HandleAsync(
        string? q, int limit, CancellationToken ct)
    {
        var term = q?.Trim();

        if (term is null || term.Length < MinimumTermLength)
        {
            return [];
        }

        var effectiveLimit = limit <= 0 ? DefaultLimit : Math.Min(limit, MaxLimit);

        IReadOnlyCollection<ItemOptionResult> results =
            await _itemRepository.SearchOptionsAsync(term, effectiveLimit, ct);

        return results.Select(result => result.ToOptionViewModel()).ToArray();
    }
}
