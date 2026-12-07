using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ReviewService.Domain.Models;

namespace ReviewService.Domain.Entities;

[Table("user")]
public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }
    
    [Required]
    [MaxLength(50)]
    public required string Username { get; set; }
    
    /// <summary>
    /// The bcrypt hash of the password. The salt is part of the hash, so no
    /// separate salt column exists.
    /// </summary>
    [Required]
    public required string PasswordHash { get; set; }
    
    [Required]
    [MaxLength(320)]
    public required string Email { get; set; }

    /// <summary>
    /// True once the address was confirmed through the link mailed by the
    /// activation flow. New registrations start unconfirmed; accounts that
    /// existed before the column was added are confirmed by the migration, so
    /// the change cannot lock anybody out.
    /// </summary>
    public bool IsEmailConfirmed { get; set; }

    /// <summary>
    /// Absolute http(s) address of the profile photo. Only the URL is stored on
    /// the user; the bytes live either with an external host or on the API's
    /// upload volume, and the <c>ProfileImages</c> storage owns the latter.
    /// </summary>
    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Either <see cref="UserRole.User"/> or <see cref="UserRole.Admin"/>. New
    /// accounts are regular users; the first administrator comes from
    /// configuration and everyone else is promoted from the admin screen.
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = UserRole.User;

    /// <summary>
    /// Rotated whenever every token issued for this account must stop working:
    /// a password reset and a role change. Access and refresh tokens carry it,
    /// so the API can reject a token that outlived its stamp instead of trusting
    /// it until it expires an hour or a week later.
    /// </summary>
    [Required]
    [MaxLength(64)]
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    [Required]
    public DateTimeOffset CreatedAt { get; init; }
    
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// When the handle last changed. The change endpoint enforces a 30-day
    /// cooldown from this instant; null means the account never changed it.
    /// Registration-derived handles start with null so the first change is free.
    /// </summary>
    public DateTimeOffset? UsernameChangedAt { get; set; }

    /// <summary>
    /// When the account was anonymized. The row stays so the reviews the user
    /// wrote keep their author; the e-mail, handle and password material are
    /// replaced with tombstone values. Every query that serves sign-in,
    /// profiles, search or token refresh filters these rows out.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }
}