using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class UserListCreateModel
{
    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }
}
