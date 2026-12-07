using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class ForgotPasswordModel
{
    [Required]
    [MaxLength(320)]
    [EmailAddress]
    public required string Email { get; set; }
}
