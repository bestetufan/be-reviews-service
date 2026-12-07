using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class RegisterViewModel
{
    [Required]
    [EmailAddress]
    [MaxLength(320)]
    public required string Email { get; set; }

    [Required]
    [MinLength(PasswordPolicy.MinLength, ErrorMessage = PasswordPolicy.Requirements)]
    [MaxLength(PasswordPolicy.MaxLength, ErrorMessage = PasswordPolicy.Requirements)]
    public required string Password { get; set; }
}
