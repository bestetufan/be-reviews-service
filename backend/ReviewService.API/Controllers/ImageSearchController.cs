using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.Application.Images;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

/// <summary>
/// Candidate cover art for the administrator's item form. The endpoint only
/// reads: nothing here persists, it just asks the provider that owns the chosen
/// category. A category without a provider answers 400, an unconfigured or
/// unreachable provider answers 503.
/// </summary>
[Authorize(Roles = UserRole.Admin)]
[ApiController]
[Route("admin/image-search")]
public class ImageSearchController(
    SearchImagesHandler searchImages,
    ListImageSearchCategoriesHandler listCategories) : ControllerBase
{
    [HttpGet("", Name = "SearchImages")]
    public async Task<ActionResult<IReadOnlyCollection<ImageCandidateViewModel>>> Search(
        [FromQuery] ImageSearchQuery query,
        CancellationToken ct)
    {
        return Ok(await searchImages.HandleAsync(query.CategoryId, query.Q, ct));
    }

    /// <summary>
    /// The category names with an automatic poster search, so the form decides
    /// whether to enable the button from the API's provider registrations
    /// rather than from a second list of its own.
    /// </summary>
    [HttpGet("categories", Name = "ListImageSearchCategories")]
    public ActionResult<IReadOnlyCollection<string>> GetCategories()
    {
        return Ok(listCategories.Handle());
    }
}
