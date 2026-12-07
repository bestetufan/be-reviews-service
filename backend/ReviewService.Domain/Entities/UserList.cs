using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

/// <summary>
/// A named collection the user builds themselves ("Favorites", "Watched in
/// 2025", ...). The name is scoped to its owner: two users may both keep a
/// list called "Favorites", but one user cannot keep two.
/// </summary>
[Table("user_list")]
public class UserList
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }

    [Required]
    [MaxLength(100)]
    public required string Name { get; set; }

    [Required]
    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; set; }

    //FK
    [Required]
    public required long UserId { get; set; }

    //Navigation Prop
    public User? User { get; set; }

    public ICollection<UserListItem> Items { get; set; } = new List<UserListItem>();
}
