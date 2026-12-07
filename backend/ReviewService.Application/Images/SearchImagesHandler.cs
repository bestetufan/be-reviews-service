using Microsoft.Extensions.Caching.Memory;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Images;

/// <summary>
/// Resolves the provider that owns a category and asks it for candidate posters.
/// The short-lived cache sits here rather than in a provider, so every provider
/// added later gets it without repeating the code, and a repeated keystroke does
/// not turn into a repeated outbound request.
/// </summary>
public class SearchImagesHandler
{
    public const int MinQueryLength = 2;

    public const int MaxQueryLength = 100;

    /// <summary>
    /// The picker shows three rows of three posters at most; more would only be
    /// scrolled past and would cost another page of provider traffic.
    /// </summary>
    public const int MaxCandidates = 9;

    public static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    private const string CacheKeyPrefix = "image-search:";

    private readonly ICategoryRepository _categoryRepository;
    private readonly ImageSearchProviderResolver _resolver;
    private readonly IMemoryCache _cache;

    public SearchImagesHandler(
        ICategoryRepository categoryRepository,
        ImageSearchProviderResolver resolver,
        IMemoryCache cache)
    {
        _categoryRepository = categoryRepository;
        _resolver = resolver;
        _cache = cache;
    }

    public async Task<IReadOnlyCollection<ImageCandidateViewModel>> HandleAsync(
        long categoryId,
        string query,
        CancellationToken ct)
    {
        var term = query.Trim();
        var normalizedTerm = string.Join(
            ' ',
            term.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        var cacheKey = $"{CacheKeyPrefix}{categoryId}:{normalizedTerm}";

        if (_cache.TryGetValue(cacheKey, out ImageCandidateViewModel[]? cached) && cached is not null)
        {
            return cached;
        }

        Category category = await _categoryRepository.GetByIdAsync(categoryId, ct)
            ?? throw new EntityNotFoundException($"No record found with id {categoryId}");

        IImageSearchProvider provider = _resolver.Resolve(category.Name)
            ?? throw new ImageSearchNotAvailableException(
                $"Automatic image search is not available for the {category.Name} category.");

        IReadOnlyCollection<ImageCandidate> candidates =
            await provider.SearchAsync(category.Name, term, MaxCandidates, ct);

        var items = candidates.Select(candidate => candidate.ToViewModel()).ToArray();

        // A miss is cached too: a title the provider does not know would
        // otherwise be asked about on every keystroke that repeats it.
        _cache.Set(cacheKey, items, CacheDuration);

        return items;
    }
}
