using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

[Table("watchlist")]
public class Watchlist
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }
    
    [Required]
    public DateTimeOffset CreatedAt { get; init; }
    
    //FK
    [Required]
    public required long UserId { get; set; }
    
    //Navigation Prop
    public User? User { get; set; }

    //FK
    [Required]
    public required long ItemId { get; set; }
    
    //Navigation Prop
    public Item? Item { get; set; }
}