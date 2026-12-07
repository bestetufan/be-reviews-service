using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class UserListAddItemModel
{
    [Required]
    public required long ItemId { get; set; }
}
