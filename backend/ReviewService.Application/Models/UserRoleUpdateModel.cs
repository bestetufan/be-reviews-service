using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class UserRoleUpdateModel
{
    [Required]
    [MaxLength(20)]
    public required string Role { get; set; }
}
