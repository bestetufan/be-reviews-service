using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class UpdateUsernameModel
{
    /// <summary>
    /// The new public handle. Shape and reserved-word rules live in
    /// <see cref="Users.UsernamePolicy"/>; this annotation only keeps an empty
    /// value from reaching the use case.
    /// </summary>
    [Required]
    [MaxLength(20)]
    public required string Username { get; set; }
}
