using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReviewService.Domain.Entities;

/// <summary>
/// One item inside a user-defined list. The pair (list, item) is unique, so a
/// list cannot hold the same title twice, while the same item may appear in any
/// number of lists and in any number of users' lists.
/// </summary>
[Table("user_list_item")]
public class UserListItem
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }

    [Required]
    public DateTimeOffset CreatedAt { get; init; }

    //FK
    [Required]
    public required long UserListId { get; set; }

    //Navigation Prop
    public UserList? UserList { get; set; }

    //FK
    [Required]
    public required long ItemId { get; set; }

    //Navigation Prop
    public Item? Item { get; set; }
}
