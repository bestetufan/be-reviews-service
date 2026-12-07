using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

[Table("review")]
public class Review
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }
    
    [Required]
    [MaxLength(50)]
    public required string Title { get; set; }
    
    /// <summary>
    /// The review text. The property cannot be called <c>Review</c> because
    /// C# forbids a member named like its enclosing type (CS0542), so the
    /// column and the API field carry that name instead.
    /// </summary>
    [MaxLength(500)]
    [Column("Review")]
    public string? ReviewText { get; set; }
    
    [Range(1, 5)]
    public byte Rating { get; set; }
    
    [Required]
    public DateTimeOffset CreatedAt { get; init; }
    
    public DateTimeOffset? UpdatedAt { get; set; }
    
    //FK
    [Required]
    public long UserId { get; set; }
    
    //Navigation Prop
    public User? User { get; set; }
    
    //FK
    [Required]
    public long ItemId { get; set; }
    
    //Navigation Prop
    public Item? Item { get; set; }
}