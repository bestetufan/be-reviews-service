using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("items")]
public class ItemController(
    SearchItemsHandler searchItems,
    SearchItemOptionsHandler searchItemOptions,
    CountItemsHandler countItems,
    GetItemGenresHandler getItemGenres,
    GetItemByIdHandler getItemById,
    GetItemReviewsHandler getItemReviews,
    CreateItemHandler createItem,
    UpdateItemHandler updateItem,
    DeleteItemHandler deleteItem) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("", Name = "SearchItems")]
    public async Task<ActionResult<IReadOnlyCollection<ItemViewModel>>> Search(
        [FromQuery] int pageIndex,
        [FromQuery] int pageSize,
        [FromQuery] string? search,
        [FromQuery] long? categoryId,
        [FromQuery] string[]? genre, CancellationToken ct)
    {
        return Ok(await searchItems.HandleAsync(
            search, categoryId, genre, pageIndex, pageSize, ct));
    }

    [AllowAnonymous]
    [HttpGet("count", Name = "CountItems")]
    public async Task<ActionResult<int>> Count(
        [FromQuery] string? search,
        [FromQuery] long? categoryId,
        [FromQuery] string[]? genre,
        CancellationToken ct)
    {
        return Ok(await countItems.HandleAsync(search, categoryId, genre, ct));
    }

    [AllowAnonymous]
    [HttpGet("genres", Name = "GetItemGenres")]
    public async Task<ActionResult<IReadOnlyCollection<ItemGenreResult>>> Genres(
        [FromQuery] long? categoryId,
        CancellationToken ct)
    {
        return Ok(await getItemGenres.HandleAsync(categoryId, ct));
    }

    [AllowAnonymous]
    [HttpGet("search", Name = "SearchItemOptions")]
    public async Task<ActionResult<IReadOnlyCollection<ItemOptionViewModel>>> SearchOptions(
        [FromQuery] string? q,
        [FromQuery] int limit,
        CancellationToken ct)
    {
        return Ok(await searchItemOptions.HandleAsync(q, limit, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}", Name = "GetItemById")]
    public async Task<ActionResult<ItemViewModel>> GetById(long id, CancellationToken ct)
    {
        return Ok(await getItemById.HandleAsync(id, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}/reviews", Name = "GetReviewsByItemId")]
    public async Task<ActionResult<IReadOnlyCollection<ReviewViewModel>>> GetReviewsByItemId(long id, CancellationToken ct)
    {
        return Ok(await getItemReviews.HandleAsync(id, ct));
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPost("", Name = "AddItem")]
    public async Task<ActionResult<ItemViewModel>> Create(ItemCreateModel model, CancellationToken ct)
    {
        ItemViewModel data = await createItem.HandleAsync(model, ct);

        return CreatedAtRoute("GetItemById", routeValues: new { id = data.Id }, value: data);
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPut("{id:long}", Name = "UpdateItem")]
    public async Task<ActionResult> Update(long id, ItemUpdateModel model, CancellationToken ct)
    {
        await updateItem.HandleAsync(id, model, ct);

        return NoContent();
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpDelete("{id:long}", Name = "DeleteItem")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteItem.HandleAsync(id, ct);

        return NoContent();
    }
}
