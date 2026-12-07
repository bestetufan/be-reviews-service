using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class LoginViewModel
{
    /// <summary>
    /// Sign-in is e-mail only. The value is deliberately not validated as an
    /// address: an unknown or malformed value must produce the same generic
    /// credential error as a wrong password.
    /// </summary>
    [Required]
    [MaxLength(320)]
    public required string Email { get; set; }

    [Required]
    [MaxLength(PasswordPolicy.MaxLength, ErrorMessage = PasswordPolicy.Requirements)]
    public required string Password { get; set; }
}
