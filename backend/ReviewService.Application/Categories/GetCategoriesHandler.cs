using ReviewService.Application.Mapping;
using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;

namespace ReviewService.Application.Categories;

public class GetCategoriesHandler
{
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoriesHandler(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyCollection<CategoryViewModel>> HandleAsync(CancellationToken ct)
    {
        IReadOnlyCollection<Category> categories = await _categoryRepository.GetAllAsync(ct);

        return categories.Select(category => category.ToViewModel()).ToArray();
    }
}
