namespace ReviewService.Application.Images;

/// <summary>
/// Picks the provider that claims a category. Kept separate from the use case so
/// the selection rule has one home and its tests do not go through a handler.
/// </summary>
public class ImageSearchProviderResolver
{
    private readonly IReadOnlyCollection<IImageSearchProvider> _providers;

    public ImageSearchProviderResolver(IEnumerable<IImageSearchProvider> providers)
    {
        _providers = providers.ToArray();
    }

    /// <summary>
    /// Every category name at least one provider claims, without duplicates and
    /// in a stable order. The administrator's item form reads this so the
    /// supported-category list has one home instead of a copy that can drift
    /// from the provider registrations.
    /// </summary>
    public IReadOnlyCollection<string> SupportedCategories =>
        _providers
            .SelectMany(provider => provider.SupportedCategories)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    /// <summary>
    /// The first provider that supports the category, matched ignoring case so a
    /// renamed "movies" still finds the catalogues. <c>null</c> means no provider
    /// offers automatic image search for it.
    /// </summary>
    public IImageSearchProvider? Resolve(string categoryName) =>
        _providers.FirstOrDefault(provider => provider.SupportedCategories
            .Contains(categoryName, StringComparer.OrdinalIgnoreCase));
}
