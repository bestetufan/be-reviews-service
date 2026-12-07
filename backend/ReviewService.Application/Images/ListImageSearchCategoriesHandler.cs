namespace ReviewService.Application.Images;

/// <summary>
/// Lists the category names with an automatic poster search. The names come
/// from the registered providers through the resolver, so this answer and the
/// search itself can never disagree; the administrator's form asks for it
/// instead of keeping its own copy of the provider setup.
/// </summary>
public class ListImageSearchCategoriesHandler(ImageSearchProviderResolver resolver)
{
    public IReadOnlyCollection<string> Handle() => resolver.SupportedCategories;
}
