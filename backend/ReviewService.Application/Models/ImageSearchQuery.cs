using System.ComponentModel.DataAnnotations;
using ReviewService.Application.Images;

namespace ReviewService.Application.Models;

/// <summary>
/// The query of <c>GET /admin/image-search</c>. The annotations are the input
/// rule: <c>[ApiController]</c> turns a violation into a 400 ProblemDetails
/// before a use case runs, the same way the item create/update models work.
/// </summary>
public class ImageSearchQuery
{
    [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "Pick a category.")]
    public long CategoryId { get; set; }

    [Required(ErrorMessage = "Type the title to search for.")]
    [MinLength(SearchImagesHandler.MinQueryLength,
        ErrorMessage = "Type at least two characters.")]
    [MaxLength(SearchImagesHandler.MaxQueryLength,
        ErrorMessage = "Search terms are limited to 100 characters.")]
    public string Q { get; set; } = string.Empty;
}
