using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class VerifyEmailModel
{
    [Required]
    [MaxLength(200)]
    public required string Token { get; set; }
}
