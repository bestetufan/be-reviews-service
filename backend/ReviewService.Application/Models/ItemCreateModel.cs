using System.ComponentModel.DataAnnotations;
using ReviewService.Application.Items;

namespace ReviewService.Application.Models;

public class ItemCreateModel
{
    [Required]
    [MaxLength(50)]
    public required string Name { get; set; }
    
    [MaxLength(200)]
    public string? Description { get; set; }
        
    public DateTimeOffset? ReleaseDate { get; set; }

    /// <summary>
    /// An absolute http(s) address. A blank value is accepted and stored as
    /// <c>null</c>; anything else (a relative path, <c>javascript:</c>,
    /// <c>data:</c>) is refused before it can reach the database.
    /// </summary>
    [MaxLength(500)]
    [RegularExpression(@"^https?://\S+$", ErrorMessage = "Image URL must be an absolute http or https address.")]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Optional genre names. Blank entries are dropped and duplicates are
    /// collapsed; the API refuses more than <see cref="ItemGenres.MaxGenres"/>
    /// entries, one longer than <see cref="ItemGenres.MaxLength"/> characters,
    /// or an entry that still carries a separator. Each entry becomes a shared
    /// genre row.
    /// </summary>
    [ItemGenres]
    public List<string>? Genres { get; set; }
    
    [Required]
    public required long CategoryId { get; set; }
}