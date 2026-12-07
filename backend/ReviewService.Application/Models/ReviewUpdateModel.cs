using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class ReviewUpdateModel
{
    [Required]
    [MaxLength(50)]
    public required string Title { get; set; }
    
    [MaxLength(500)]
    public string? Review { get; set; }
    
    [Range(1, 5)]
    public byte Rating { get; set; }
}
