using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class ResetPasswordModel
{
    [Required]
    [MaxLength(200)]
    public required string Token { get; set; }

    [Required]
    [MinLength(PasswordPolicy.MinLength, ErrorMessage = PasswordPolicy.Requirements)]
    [MaxLength(PasswordPolicy.MaxLength, ErrorMessage = PasswordPolicy.Requirements)]
    public required string NewPassword { get; set; }
}
