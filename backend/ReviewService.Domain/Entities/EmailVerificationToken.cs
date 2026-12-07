using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

/// <summary>
/// One activation request for an account. Like <see cref="PasswordResetToken"/>,
/// only the SHA-256 hash of the token is stored, so a database leak cannot be
/// replayed against the verification endpoint. The row is kept after use
/// instead of deleted: <see cref="UsedAt"/> is what makes the token single-use
/// and what counts the hourly e-mail budget.
/// </summary>
[Table("email_verification_tokens")]
public class EmailVerificationToken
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
    /// Lowercase hexadecimal SHA-256 of the token that was mailed out. The
    /// token itself is 32 random bytes, so a plain hash is enough; the row is
    /// looked up by this column through its unique index.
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
