using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

public class WatchlistCreateModel
{
    [Required]
    public required long ItemId { get; set; }
}