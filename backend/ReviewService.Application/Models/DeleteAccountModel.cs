using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

/// <summary>
/// Self-service deletion asks for the current password, so a stolen access
/// token alone cannot remove the account. The administrator endpoint has no
/// password field: the role check already authorises the caller.
/// </summary>
public class DeleteAccountModel
{
    [Required]
    [MaxLength(200)]
    public required string Password { get; set; }
}
