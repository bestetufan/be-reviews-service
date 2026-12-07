using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ReviewService.Application.Models;

public class RefreshTokenViewModel
{
    [Required]
    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; set; }
}
