using System.ComponentModel.DataAnnotations;

namespace ReviewService.Application.Models;

/// <summary>Payload for creating or renaming a genre.</summary>
public sealed record GenreNameModel
{
    [Required]
    public required string Name { get; init; }
}
