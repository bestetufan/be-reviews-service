using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

/// <summary>
/// One password reset request. Only the SHA-256 hash of the token is stored, so
/// a database leak cannot be replayed against the reset endpoint. The row is
/// kept after use instead of deleted: <see cref="UsedAt"/> is what makes the
/// token single-use and what counts the hourly e-mail budget.
/// </summary>
[Table("password_resets")]
public class PasswordResetToken
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }

    //FK
    [Required]
    public long UserId { get; set; }

    //Navigation Prop
    public User? User { get; set; }

    /// <summary>
    /// Lowercase hexadecimal SHA-256 of the token that was mailed out.
    /// </summary>
    [Required]
    [MaxLength(64)]
    public required string TokenHash { get; set; }

    [Required]
    public DateTime ExpiresAt { get; init; }

    public DateTimeOffset? UsedAt { get; set; }

    [Required]
    public DateTimeOffset CreatedAt { get; init; }
}
