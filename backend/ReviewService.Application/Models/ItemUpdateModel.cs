using System.ComponentModel.DataAnnotations;
using ReviewService.Application.Items;

namespace ReviewService.Application.Models;

public class ItemUpdateModel
{
    [Required]
    [MaxLength(50)]
    public required string Name { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    public DateTimeOffset? ReleaseDate { get; set; }

    /// <summary>
    /// Same rule as <see cref="ItemCreateModel.ImageUrl"/>: absolute http(s)
    /// only, and a blank value clears the stored image.
    /// </summary>
    [MaxLength(500)]
    [RegularExpression(@"^https?://\S+$", ErrorMessage = "Image URL must be an absolute http or https address.")]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Replaces the stored genre list. Omitted or empty clears every genre; the
    /// same bounds as <see cref="ItemCreateModel.Genres"/> apply.
    /// </summary>
    [ItemGenres]
    public List<string>? Genres { get; set; }

    [Required]
    public required long CategoryId { get; set; }
}
