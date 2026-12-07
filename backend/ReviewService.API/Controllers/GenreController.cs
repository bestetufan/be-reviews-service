using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.Application.Genres;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

[ApiController]
[Route("genres")]
public class GenreController(
    GetGenresHandler getGenres,
    GetGenresForManagementHandler getGenresForManagement,
    GetGenreForManagementHandler getGenreForManagement,
    CreateGenreHandler createGenre,
    UpdateGenreHandler updateGenre,
    DeleteGenreHandler deleteGenre) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("", Name = "GetGenres")]
    public async Task<ActionResult<IReadOnlyCollection<GenreViewModel>>> GetAll(CancellationToken ct)
    {
        return Ok(await getGenres.HandleAsync(ct));
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpGet("manage", Name = "GetGenresForManagement")]
    public async Task<ActionResult<IReadOnlyCollection<GenreManagementViewModel>>> GetForManagement(
        CancellationToken ct)
    {
        return Ok(await getGenresForManagement.HandleAsync(ct));
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpGet("manage/{id:long}", Name = "GetGenreForManagement")]
    public async Task<ActionResult<GenreManagementViewModel>> GetForManagementById(
        long id,
        CancellationToken ct)
    {
        return Ok(await getGenreForManagement.HandleAsync(id, ct));
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPost("", Name = "AddGenre")]
    public async Task<ActionResult<GenreManagementViewModel>> Create(GenreNameModel model, CancellationToken ct)
    {
        var created = await createGenre.HandleAsync(model, ct);
        return CreatedAtRoute("GetGenreForManagement", new { id = created.Id }, created);
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpPut("{id:long}", Name = "UpdateGenre")]
    public async Task<ActionResult> Update(long id, GenreNameModel model, CancellationToken ct)
    {
        await updateGenre.HandleAsync(id, model, ct);
        return NoContent();
    }

    [Authorize(Roles = UserRole.Admin)]
    [HttpDelete("{id:long}", Name = "DeleteGenre")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteGenre.HandleAsync(id, ct);
        return NoContent();
    }
}
