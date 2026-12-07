using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// Persistence for the Item aggregate. It stores and loads rows only; the
/// uniqueness check, the not-found decision and the idempotent delete live in
/// the use cases. The only domain exception thrown here translates a unique
/// constraint violation that slipped past a handler check because of a race.
/// </summary>
public class ItemRepository : IItemRepository
{
    private readonly ReviewServiceDbContext _context;

    public ItemRepository(ReviewServiceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyCollection<ItemSearchResult>> SearchAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        int pageIndex,
        int pageSize, CancellationToken ct)
    {
        var safePageIndex = Math.Max(pageIndex, 1);
        var safePageSize = Math.Max(pageSize, 0);
        var offset = ((long)safePageIndex - 1) * safePageSize;
        var genreFilters = NormalizeGenreFilters(genres);

        if (string.IsNullOrWhiteSpace(search) && genreFilters.Length == 0)
        {
            // No term and no genre means the plain catalogue listing: newest
            // first, the requested page size, and the category joined for its
            // name. The identity id is assigned in insertion order, so a
            // descending id is the creation order and the primary-key index
            // already serves it. The genre array is assembled from the join
            // table in the administrator's order.
            FormattableString listing = $"""
                SELECT
                    i."Id" AS "Id",
                    i."Name" AS "Name",
                    i."Description" AS "Description",
                    i."ReleaseDate" AS "ReleaseDate",
                    i."ImageUrl" AS "ImageUrl",
                    COALESCE(
                        (
                            SELECT array_agg(g."Name" ORDER BY ig."Position")
                            FROM "item_genre" AS ig
                            INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                            WHERE ig."ItemId" = i."Id"
                        ),
                        ARRAY[]::text[]
                    ) AS "Genres",
                    i."CategoryId" AS "CategoryId",
                    c."Name" AS "CategoryName",
                    0.0::double precision AS "Rank"
                FROM "item" AS i
                INNER JOIN "category" AS c ON c."Id" = i."CategoryId"
                WHERE ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
                ORDER BY i."Id" DESC
                LIMIT {safePageSize} OFFSET {offset}
                """;

            return await _context.Database.SqlQuery<ItemSearchResult>(listing).ToListAsync(ct);
        }

        if (string.IsNullOrWhiteSpace(search))
        {
            // A genre filter compares stored names through immutable_normalize,
            // so "sci-fi" finds "Sci-Fi" and "cizgi roman" finds "Çizgi Roman".
            FormattableString listing = $"""
                SELECT
                    i."Id" AS "Id",
                    i."Name" AS "Name",
                    i."Description" AS "Description",
                    i."ReleaseDate" AS "ReleaseDate",
                    i."ImageUrl" AS "ImageUrl",
                    COALESCE(
                        (
                            SELECT array_agg(g."Name" ORDER BY ig."Position")
                            FROM "item_genre" AS ig
                            INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                            WHERE ig."ItemId" = i."Id"
                        ),
                        ARRAY[]::text[]
                    ) AS "Genres",
                    i."CategoryId" AS "CategoryId",
                    c."Name" AS "CategoryName",
                    0.0::double precision AS "Rank"
                FROM "item" AS i
                INNER JOIN "category" AS c ON c."Id" = i."CategoryId"
                WHERE ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
                  AND EXISTS (
                      SELECT 1
                      FROM "item_genre" AS ig
                      INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                      WHERE ig."ItemId" = i."Id"
                        AND immutable_normalize(g."Name") IN (
                            SELECT immutable_normalize(selected.genre_name)
                            FROM unnest({genreFilters}::text[]) AS selected(genre_name)
                        )
                  )
                ORDER BY i."Id" DESC
                LIMIT {safePageSize} OFFSET {offset}
                """;

            return await _context.Database.SqlQuery<ItemSearchResult>(listing).ToListAsync(ct);
        }

        var term = search.Trim();

        // `word_similarity` compares the term with the closest word inside the
        // name, which is what makes a typo reach a longer name: "duns" scores
        // 0.2 against the whole of "Dune Messiah" but 0.6 against its first
        // word. `<%` is the indexable form of that comparison (the
        // gin_trgm_ops index serves its right operand) and reads
        // pg_trgm.word_similarity_threshold, so the transaction lowers it to
        // 0.5: the default 0.6 sits exactly on "duns" and excludes "iphne"
        // (0.5). The full-text branch leads with a fixed bonus so every FTS
        // match sorts above a trigram-only one, then the two scores refine the
        // order. The id tiebreaker makes paging stable.
        //
        // A multi-word term is additionally required to match every word: the
        // word-similarity branch alone compares the phrase with the best extent,
        // so "kill bill" would still match "To Kill a Mockingbird" through the
        // word "kill". The NOT EXISTS drops a candidate whose name is missing
        // any word, which leaves the typo tolerance per word intact
        // ("kill bil" still reaches "Kill Bill") without widening the result.
        FormattableString sql = $"""
            SELECT
                i."Id" AS "Id",
                i."Name" AS "Name",
                i."Description" AS "Description",
                i."ReleaseDate" AS "ReleaseDate",
                i."ImageUrl" AS "ImageUrl",
                COALESCE(
                    (
                        SELECT array_agg(g."Name" ORDER BY ig."Position")
                        FROM "item_genre" AS ig
                        INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                        WHERE ig."ItemId" = i."Id"
                    ),
                    ARRAY[]::text[]
                ) AS "Genres",
                i."CategoryId" AS "CategoryId",
                c."Name" AS "CategoryName",
                (
                    CASE
                        WHEN i."SearchVector" @@ websearch_to_tsquery('simple', immutable_normalize({term}))
                        THEN 10.0
                        ELSE 0.0
                    END
                    + ts_rank_cd(i."SearchVector", websearch_to_tsquery('simple', immutable_normalize({term})))
                    + word_similarity(immutable_normalize({term}), immutable_normalize(i."Name"))
                )::double precision AS "Rank"
            FROM "item" AS i
            INNER JOIN "category" AS c ON c."Id" = i."CategoryId"
            WHERE (
                    i."SearchVector" @@ websearch_to_tsquery('simple', immutable_normalize({term}))
                    OR (
                        immutable_normalize({term}) <% immutable_normalize(i."Name")
                        AND NOT EXISTS (
                            SELECT 1
                            FROM regexp_split_to_table(
                                immutable_normalize({term}), '[^[:alnum:]]+') AS w(word)
                            WHERE w.word <> ''
                              AND NOT (immutable_normalize(w.word) <% immutable_normalize(i."Name"))
                        )
                    )
                )
                AND (cardinality({genreFilters}::text[]) = 0 OR EXISTS (
                    SELECT 1
                    FROM "item_genre" AS ig
                    INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                    WHERE ig."ItemId" = i."Id"
                      AND immutable_normalize(g."Name") IN (
                          SELECT immutable_normalize(selected.genre_name)
                          FROM unnest({genreFilters}::text[]) AS selected(genre_name)
                      )
                ))
                AND ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
            ORDER BY "Rank" DESC, i."Id"
            LIMIT {safePageSize} OFFSET {offset}
            """;

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await TrigramSearch.SetWordSimilarityThresholdAsync(_context, ct);

        var rows = await _context.Database.SqlQuery<ItemSearchResult>(sql).ToListAsync(ct);

        await transaction.CommitAsync(ct);

        return rows;
    }

    public async Task<IReadOnlyCollection<ItemOptionResult>> SearchOptionsAsync(
        string term, int limit, CancellationToken ct)
    {
        var safeLimit = Math.Max(limit, 0);
        // The term reaches LIKE as data, so its own wildcards are escaped: a
        // user who types "%" searches for a percent sign instead of the whole
        // catalogue.
        var pattern = EscapeLikePattern(term);

        // The prefix test is repeated in the ORDER BY so a name that starts with
        // the term leads and the rest follow alphabetically. Both sides run
        // through immutable_normalize, the expression IX_item_Name_Trgm indexes:
        // the comparison stays case- and accent-insensitive like every other
        // search, and the trigram index can still serve the leading wildcard.
        FormattableString sql = $"""
            SELECT
                i."Id" AS "Id",
                i."Name" AS "Name",
                c."Name" AS "CategoryName"
            FROM "item" AS i
            INNER JOIN "category" AS c ON c."Id" = i."CategoryId"
            WHERE immutable_normalize(i."Name") LIKE '%' || immutable_normalize({pattern}) || '%' ESCAPE '\'
            ORDER BY
                (immutable_normalize(i."Name") LIKE immutable_normalize({pattern}) || '%' ESCAPE '\') DESC,
                immutable_normalize(i."Name"),
                i."Id"
            LIMIT {safeLimit}
            """;

        return await _context.Database.SqlQuery<ItemOptionResult>(sql).ToListAsync(ct);
    }

    /// <summary>
    /// Escapes the LIKE metacharacters so the term searches for itself. The
    /// backslash goes first, otherwise the escapes it introduces would be
    /// escaped a second time.
    /// </summary>
    private static string EscapeLikePattern(string term) => term
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_");

    private static string[] NormalizeGenreFilters(IReadOnlyCollection<string>? genres) =>
        genres?
            .Where(genre => !string.IsNullOrWhiteSpace(genre))
            .Select(genre => genre.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray()
        ?? [];

    public async Task<int> CountAsync(
        string? search,
        long? categoryId,
        IReadOnlyCollection<string>? genres,
        CancellationToken ct)
    {
        var genreFilters = NormalizeGenreFilters(genres);

        if (string.IsNullOrWhiteSpace(search) && genreFilters.Length == 0)
        {
            var query = _context.Items.AsNoTracking();

            if (categoryId is > 0)
            {
                query = query.Where(q => q.CategoryId == categoryId);
            }

            return await query.CountAsync(ct);
        }

        if (string.IsNullOrWhiteSpace(search))
        {
            // The same normalized comparison as the listing, so the count and
            // the page it counts can never disagree about a genre.
            FormattableString listingCount = $"""
                SELECT COUNT(*)::integer AS "Value"
                FROM "item" AS i
                WHERE ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
                  AND EXISTS (
                      SELECT 1
                      FROM "item_genre" AS ig
                      INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                      WHERE ig."ItemId" = i."Id"
                        AND immutable_normalize(g."Name") IN (
                            SELECT immutable_normalize(selected.genre_name)
                            FROM unnest({genreFilters}::text[]) AS selected(genre_name)
                        )
                  )
                """;

            return await _context.Database.SqlQuery<int>(listingCount).SingleAsync(ct);
        }

        var term = search.Trim();
        FormattableString sql = $"""
            SELECT COUNT(*)::integer AS "Value"
            FROM "item" AS i
            WHERE (
                    i."SearchVector" @@ websearch_to_tsquery('simple', immutable_normalize({term}))
                    OR (
                        immutable_normalize({term}) <% immutable_normalize(i."Name")
                        AND NOT EXISTS (
                            SELECT 1
                            FROM regexp_split_to_table(
                                immutable_normalize({term}), '[^[:alnum:]]+') AS w(word)
                            WHERE w.word <> ''
                              AND NOT (immutable_normalize(w.word) <% immutable_normalize(i."Name"))
                        )
                    )
                )
                AND (cardinality({genreFilters}::text[]) = 0 OR EXISTS (
                    SELECT 1
                    FROM "item_genre" AS ig
                    INNER JOIN "genre" AS g ON g."Id" = ig."GenreId"
                    WHERE ig."ItemId" = i."Id"
                      AND immutable_normalize(g."Name") IN (
                          SELECT immutable_normalize(selected.genre_name)
                          FROM unnest({genreFilters}::text[]) AS selected(genre_name)
                      )
                ))
                AND ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
            """;

        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        await TrigramSearch.SetWordSimilarityThresholdAsync(_context, ct);

        var count = await _context.Database.SqlQuery<int>(sql).SingleAsync(ct);

        await transaction.CommitAsync(ct);

        return count;
    }

    public async Task<IReadOnlyCollection<ItemGenreResult>> GetGenresAsync(
        long? categoryId, CancellationToken ct)
    {
        // Only genres that at least one item carries are offered as a filter.
        // The count orders the busiest genres first so the collapsed row keeps
        // the most useful chips; ties fall back to the case-insensitive name.
        FormattableString sql = $"""
            SELECT g."Name" AS "Name", COUNT(DISTINCT i."Id")::int AS "ItemCount"
            FROM "genre" AS g
            INNER JOIN "item_genre" AS ig ON ig."GenreId" = g."Id"
            INNER JOIN "item" AS i ON i."Id" = ig."ItemId"
            WHERE ({categoryId}::bigint IS NULL OR i."CategoryId" = {categoryId}::bigint)
            GROUP BY g."Id", g."Name"
            ORDER BY COUNT(DISTINCT i."Id") DESC, immutable_normalize(g."Name"), g."Name"
            """;

        return await _context.Database.SqlQuery<ItemGenreResult>(sql).ToListAsync(ct);
    }

    public async Task<IReadOnlyCollection<Genre>> GetAllGenresAsync(CancellationToken ct)
    {
        return await _context.Genres
            .AsNoTracking()
            .OrderBy(q => q.NormalizedName)
            .ThenBy(q => q.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyCollection<Genre>> GetOrCreateGenresAsync(
        IReadOnlyCollection<string> names, CancellationToken ct)
    {
        if (names.Count == 0)
        {
            return [];
        }

        var inputNames = names.ToArray();
        FormattableString normalizeNamesSql = $"""
            SELECT immutable_normalize(value) AS "Value"
            FROM unnest({inputNames}::text[]) WITH ORDINALITY AS input(value, position)
            ORDER BY position
            """;
        var normalizedNamesByInput = await _context.Database
            .SqlQuery<string>(normalizeNamesSql)
            .ToListAsync(ct);
        if (normalizedNamesByInput.Any(normalized => normalized.Length > Genre.MaxNameLength))
        {
            throw new InvalidGenreNameException(
                $"Genre names must be no longer than {Genre.MaxNameLength} characters after normalization.");
        }

        // A List keeps Contains bound to List<T>.Contains. With C# 14 an array
        // binds Contains to MemoryExtensions.Contains over a ReadOnlySpan, which
        // the EF Core 8 expression interpreter cannot evaluate on .NET 10.
        var normalizedNames = normalizedNamesByInput
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var genres = await _context.Genres
            .Where(q => normalizedNames.Contains(q.NormalizedName))
            .ToListAsync(ct);

        var missing = normalizedNames
            .Where(normalized => genres.All(q => q.NormalizedName != normalized))
            .Select(normalized => new Genre
            {
                Name = inputNames[normalizedNamesByInput.IndexOf(normalized)].Trim(),
                NormalizedName = normalized
            })
            .ToArray();

        if (missing.Length > 0)
        {
            _context.Genres.AddRange(missing);

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // A concurrent request inserted the same genre first. Drop the
                // losing instances and read the committed rows instead; a genre
                // that is still missing will be inserted with the item save.
                foreach (var genre in missing)
                {
                    _context.Entry(genre).State = EntityState.Detached;
                }

                genres = await _context.Genres
                    .Where(q => normalizedNames.Contains(q.NormalizedName))
                    .ToListAsync(ct);
            }

            genres.AddRange(missing.Where(genre =>
                genres.All(existing => existing.NormalizedName != genre.NormalizedName)));
        }

        return normalizedNames
            .Select(normalized => genres.First(genre =>
                genre.NormalizedName == normalized))
            .ToArray();
    }

    public async Task<IReadOnlyCollection<Item>> GetByCategoryIdAsync(long categoryId, CancellationToken ct)
    {
        return await _context.Items
            .Where(q => q.CategoryId == categoryId)
            .OrderByDescending(q => q.Id)
            .Include(q => q.Category)
            .Include(q => q.ItemGenres)
            .ThenInclude(q => q.Genre)
            .ToListAsync(ct);
    }

    public async Task<bool> AnyByCategoryIdAsync(long categoryId, CancellationToken ct)
    {
        return await _context.Items.AnyAsync(q => q.CategoryId == categoryId, ct);
    }

    public async Task<bool> AnyByGenreIdAsync(long genreId, CancellationToken ct)
    {
        return await _context.ItemGenres.AnyAsync(q => q.GenreId == genreId, ct);
    }

    public async Task<Item?> GetByIdAsync(long id, CancellationToken ct)
    {
        return await _context.Items
            .Include(q => q.Category)
            .Include(q => q.ItemGenres)
            .ThenInclude(q => q.Genre)
            .FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<bool> AnyByNameAndCategoryAsync(
        string name, long categoryId, long? excludeId, CancellationToken ct)
    {
        var normalized = name.ToLower();

        var query = _context.Items.Where(q =>
            q.CategoryId == categoryId && q.Name.ToLower() == normalized);

        if (excludeId is { } id)
        {
            query = query.Where(q => q.Id != id);
        }

        return await query.AnyAsync(ct);
    }

    public async Task<long> AddAsync(Item item, CancellationToken ct)
    {
        await _context.Items.AddAsync(item, ct);
        await SaveChangesAsync(ct);

        return item.Id;
    }

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent insert passed AnyByNameAndCategoryAsync first; the
            // unique index is the last word, and the client should still see a
            // 409 instead of a 500.
            throw new ItemExistsException(
                "Item with the same name already exists in this category", exception);
        }
    }

    public async Task DeleteAsync(Item item, CancellationToken ct)
    {
        // Reviews and watchlist rows cascade with the item (both FKs are CASCADE),
        // so a delete cannot violate a foreign key. The genre join rows cascade
        // too; the shared genre rows themselves stay in the catalogue.
        _context.Items.Remove(item);
        await _context.SaveChangesAsync(ct);
    }
}
