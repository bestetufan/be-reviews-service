using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class CategoryCreateModel
{
    [Required]
    [MaxLength(50)]
    public required string Name { get; set; }
}