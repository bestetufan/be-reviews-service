using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Categories;

public class UpdateCategoryHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly ICategoryRepository _categoryRepository;

    public UpdateCategoryHandler(TimeProvider timeProvider, ICategoryRepository categoryRepository)
    {
        _timeProvider = timeProvider;
        _categoryRepository = categoryRepository;
    }

    public async Task HandleAsync(long id, CategoryUpdateModel model, CancellationToken ct)
    {
        Category category = await _categoryRepository.GetByIdAsync(id, ct)
            ?? throw new EntityNotFoundException($"No record found with id {id}");

        if (await _categoryRepository.AnyByNameAsync(model.Name, excludeId: id, ct))
        {
            throw new CategoryExistsException("Category with the same name already exists");
        }

        // The loaded entity is tracked, so only the editable fields change. No
        // _context.Update(entity): the id and the creation timestamp stay put.
        category.Name = model.Name;
        category.UpdatedAt = _timeProvider.GetUtcNow();

        await _categoryRepository.SaveChangesAsync(ct);
    }
}
