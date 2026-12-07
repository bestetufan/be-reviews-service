using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.API.Extensions;
using ReviewService.Application.Reviews;
using ReviewService.Application.Models;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("reviews")]
public class ReviewController(
    GetReviewByIdHandler getReviewById,
    CreateReviewHandler createReview,
    UpdateReviewHandler updateReview,
    DeleteReviewHandler deleteReview) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:long}", Name = "GetReviewById")]
    public async Task<ActionResult<ReviewViewModel>> GetById(long id, CancellationToken ct)
    {
        return Ok(await getReviewById.HandleAsync(id, ct));
    }

    [HttpPost("", Name = "AddReview")]
    public async Task<ActionResult<ReviewViewModel>> Create(ReviewCreateModel model, CancellationToken ct)
    {
        ReviewViewModel data = await createReview.HandleAsync(User.GetUserId(), model, ct);

        return CreatedAtRoute("GetReviewById", routeValues: new { id = data.Id }, value: data);
    }

    [HttpPut("{id:long}", Name = "UpdateReview")]
    public async Task<ActionResult> Update(long id, ReviewUpdateModel model, CancellationToken ct)
    {
        await updateReview.HandleAsync(id, User.GetUserId(), model, ct);

        return NoContent();
    }

    [HttpDelete("{id:long}", Name = "DeleteReview")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteReview.HandleAsync(id, User.GetUserId(), ct);

        return NoContent();
    }
}
