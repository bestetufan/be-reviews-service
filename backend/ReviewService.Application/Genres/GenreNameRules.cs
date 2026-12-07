using ReviewService.Application.Exceptions;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Genres;

internal static class GenreNameRules
{
    public const int MaxLength = Genre.MaxNameLength;

    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidGenreNameException(
                $"Genre names must be between 1 and {MaxLength} characters.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length is 0 or > MaxLength)
        {
            throw new InvalidGenreNameException(
                $"Genre names must be between 1 and {MaxLength} characters.");
        }

        return trimmed;
    }
}
