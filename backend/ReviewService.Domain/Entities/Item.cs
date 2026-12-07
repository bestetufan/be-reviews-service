using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

[Table("item")]
public class Item
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }
    
    [Required]
    [MaxLength(50)]
    public required string Name { get; set; }
    
    [MaxLength(200)]
    public string? Description { get; set; }
    
    public DateTimeOffset? ReleaseDate { get; set; }

    /// <summary>
    /// Absolute http(s) address of the cover art. Only the URL is stored; the
    /// image itself stays with whoever hosts it, so the catalogue never carries
    /// binaries and no storage is involved.
    /// </summary>
    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// The item's genres through the <c>item_genre</c> join table. A genre is a
    /// shared row, so renaming or reusing one never duplicates the name across
    /// items. An item may carry several ("Drama", "Sci-Fi") or none.
    /// </summary>
    public ICollection<ItemGenre> ItemGenres { get; set; } = [];
    
    [Required]
    public DateTimeOffset CreatedAt { get; init; }
    
    public DateTimeOffset? UpdatedAt { get; set; }
    
    //FK
    [Required]
    public required long CategoryId { get; set; }
    
    //Navigation Prop
    public Category? Category { get; set; }
}