using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Categories;

public class CreateCategoryHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly ICategoryRepository _categoryRepository;

    public CreateCategoryHandler(TimeProvider timeProvider, ICategoryRepository categoryRepository)
    {
        _timeProvider = timeProvider;
        _categoryRepository = categoryRepository;
    }

    public async Task<CategoryViewModel> HandleAsync(CategoryCreateModel model, CancellationToken ct)
    {
        if (await _categoryRepository.AnyByNameAsync(model.Name, excludeId: null, ct))
        {
            throw new CategoryExistsException("Category with the same name already exists");
        }

        var newCategory = new Category
        {
            Name = model.Name,
            CreatedAt = _timeProvider.GetUtcNow()
        };

        var categoryId = await _categoryRepository.AddAsync(newCategory, ct);

        return new CategoryViewModel
        {
            Id = categoryId,
            Name = newCategory.Name
        };
    }
}
