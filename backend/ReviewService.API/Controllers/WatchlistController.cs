using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.API.Extensions;
using ReviewService.Application.Watchlists;
using ReviewService.Application.Models;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("watchlists")]
public class WatchlistController(
    CreateWatchlistHandler createWatchlist,
    DeleteWatchlistHandler deleteWatchlist) : ControllerBase
{
    [HttpPost("", Name = "AddWatchlist")]
    public async Task<ActionResult> Create(WatchlistCreateModel model, CancellationToken ct)
    {
        await createWatchlist.HandleAsync(User.GetUserId(), model.ItemId, ct);

        return NoContent();
    }

    [HttpDelete("{itemId:long}", Name = "DeleteWatchlist")]
    public async Task<ActionResult> Delete(long itemId, CancellationToken ct)
    {
        await deleteWatchlist.HandleAsync(User.GetUserId(), itemId, ct);

        return NoContent();
    }
}
