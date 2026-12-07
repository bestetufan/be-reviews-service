using ReviewService.Application.Models;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Repositories;

public interface IItemRepository
{
    /// <summary>
    /// Returns one page of items. A non-empty <paramref name="search"/> matches
    /// the item name with full-text search and trigram similarity; an empty one
    /// keeps the plain id-ordered listing. Any non-empty genre filter keeps
    /// items that carry at least one selected genre. The rows are a thin
    /// projection, not entities.
    /// </summary>
    Task<IReadOnlyCollection<ItemSearchResult>> SearchAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        int pageIndex,
        int pageSize, CancellationToken ct);

    /// <summary>
    /// Returns at most <paramref name="limit"/> items whose name contains
    /// <paramref name="term"/>, as the picker labels them. A name that starts
    /// with the term leads, the rest follow alphabetically. The LIKE wildcards
    /// inside the term are treated as literal characters.
    /// </summary>
    Task<IReadOnlyCollection<ItemOptionResult>> SearchOptionsAsync(
        string term, int limit, CancellationToken ct);

    Task<int> CountAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        CancellationToken ct);

    /// <summary>
    /// The distinct genres that at least one item carries, optionally narrowed
    /// to one category, with how many items carry each one. The filter UI reads
    /// the list instead of deriving it from the current page, so a genre on a
    /// later page is still offered. The busiest genres come first; ties are
    /// alphabetical.
    /// </summary>
    Task<IReadOnlyCollection<ItemGenreResult>> GetGenresAsync(long? categoryId, CancellationToken ct);

    /// <summary>
    /// Every genre in the catalogue, ordered by its normalized name. The admin
    /// item form searches this list, including genres that no item uses yet.
    /// </summary>
    Task<IReadOnlyCollection<Genre>> GetAllGenresAsync(CancellationToken ct);

    /// <summary>
    /// Resolves each name to its stored genre, creating the missing rows first.
    /// The returned list keeps the input order. Callers pass already normalized
    /// names, so the result can be attached to an item without a second lookup.
    /// </summary>
    Task<IReadOnlyCollection<Genre>> GetOrCreateGenresAsync(
        IReadOnlyCollection<string> names, CancellationToken ct);

    Task<IReadOnlyCollection<Item>> GetByCategoryIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// Answers whether the category holds at least one item. Deletion only needs
    /// the yes/no, not the exact number, so this stops at the first row.
    /// </summary>
    Task<bool> AnyByCategoryIdAsync(long categoryId, CancellationToken ct);

    /// <summary>
    /// Answers whether any item uses the genre. Deletion only needs the yes/no,
    /// not the exact number, so this stops at the first row.
    /// </summary>
    Task<bool> AnyByGenreIdAsync(long genreId, CancellationToken ct);

    /// <summary>
    /// Returns the stored item with its category, or <c>null</c> when no row
    /// matches. The "not found" decision belongs to the use case.
    /// </summary>
    Task<Item?> GetByIdAsync(long id, CancellationToken ct);

    /// <summary>
    /// Answers whether an item with this name already exists in the category,
    /// ignoring case. The same name is allowed in another category, because a
    /// work can be a game and a series. <paramref name="excludeId"/> skips one
    /// row so an item can keep its own name.
    /// </summary>
    Task<bool> AnyByNameAndCategoryAsync(
        string name, long categoryId, long? excludeId, CancellationToken ct);

    Task<long> AddAsync(Item item, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    Task DeleteAsync(Item item, CancellationToken ct);
}
