using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.Application.Categories;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("categories")]
public class CategoryController(
    GetCategoriesHandler getCategories,
    GetCategoryByIdHandler getCategoryById,
    GetCategoryItemsHandler getCategoryItems,
    CreateCategoryHandler createCategory,
    UpdateCategoryHandler updateCategory,
    DeleteCategoryHandler deleteCategory) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("", Name = "GetCategories")]
    public async Task<ActionResult<IReadOnlyCollection<CategoryViewModel>>> GetAll(CancellationToken ct)
    {
        return Ok(await getCategories.HandleAsync(ct));
    }

    [HttpGet("{id:long}", Name = "GetCategoryById")]
    public async Task<ActionResult<CategoryViewModel>> GetById(long id, CancellationToken ct)
    {
        return Ok(await getCategoryById.HandleAsync(id, ct));
    }

    [HttpGet("{id:long}/items", Name = "GetItemsByCategoryId")]
    public async Task<ActionResult<IReadOnlyCollection<ItemViewModel>>> GetItemsByCategoryId(long id, CancellationToken ct)
    {
        return Ok(await getCategoryItems.HandleAsync(id, ct));
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPost("", Name = "AddCategory")]
    public async Task<ActionResult<CategoryViewModel>> Create(CategoryCreateModel model, CancellationToken ct)
    {
        CategoryViewModel data = await createCategory.HandleAsync(model, ct);

        return CreatedAtRoute("GetCategoryById", routeValues: new { id = data.Id }, value: data);
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPut("{id:long}", Name = "UpdateCategory")]
    public async Task<ActionResult> Update(long id, CategoryUpdateModel model, CancellationToken ct)
    {
        await updateCategory.HandleAsync(id, model, ct);

        return NoContent();
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpDelete("{id:long}", Name = "DeleteCategory")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteCategory.HandleAsync(id, ct);

        return NoContent();
    }
}
