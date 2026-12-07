using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Categories;

public class GetCategoryByIdHandler
{
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoryByIdHandler(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<CategoryViewModel> HandleAsync(long id, CancellationToken ct)
    {
        Category category = await _categoryRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        return category.ToViewModel();
    }
}
