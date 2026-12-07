using Microsoft.EntityFrameworkCore;

namespace ReviewService.Infrastructure.Repositories;

/// <summary>
/// The <c>pg_trgm</c> settings the item and username searches share.
/// </summary>
internal static class TrigramSearch
{
    /// <summary>
    /// The word-similarity threshold both searches rely on. It is applied per
    /// transaction, because a session-wide value would follow a pooled
    /// connection into unrelated work and <c>SET LOCAL</c> cannot take a
    /// parameter.
    /// </summary>
    private const string WordSimilarityThreshold = "0.5";

    public static Task SetWordSimilarityThresholdAsync(
        ReviewServiceDbContext context, CancellationToken ct)
    {
        return context.Database.ExecuteSqlAsync(
            $"SELECT set_config('pg_trgm.word_similarity_threshold', {WordSimilarityThreshold}, true)",
            ct);
    }
}
