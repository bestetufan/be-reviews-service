using System.ComponentModel.DataAnnotations;
using ReviewService.Domain.Entities;

namespace ReviewService.Application.Items;

/// <summary>
/// The bounds a genre list has to respect: at most <see cref="MaxGenres"/>
/// entries, each at most <see cref="MaxLength"/> characters after trimming.
/// </summary>
public static class ItemGenres
{
    public const int MaxGenres = 10;

    public const int MaxLength = Genre.MaxNameLength;

    /// <summary>
    /// Characters that mean "more than one genre". The API takes one name per
    /// array entry, so a comma or a semicolon inside an entry is a mistake, not
    /// a separator to guess at.
    /// </summary>
    public static readonly char[] Separators = [',', ';', '|', '\r', '\n'];

    /// <summary>
    /// Trims every entry, drops the blanks and collapses case-insensitive
    /// duplicates. The input order is kept, so the administrator's ordering is
    /// what the item page shows.
    /// </summary>
    public static List<string> Normalize(IEnumerable<string>? genres)
    {
        var normalized = new List<string>();

        if (genres is null)
        {
            return normalized;
        }

        foreach (var genre in genres)
        {
            var value = genre?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                continue;
            }

            var key = Genre.NormalizeName(value);

            if (!normalized.Exists(existing => Genre.NormalizeName(existing) == key))
            {
                normalized.Add(value);
            }
        }

        return normalized;
    }

    /// <summary>
    /// Answers whether a single entry is a usable genre name: non-blank, within
    /// the length bound and free of separator characters.
    /// </summary>
    public static bool IsValidName(string? name)
    {
        var value = name?.Trim();

        return !string.IsNullOrEmpty(value)
               && value.Length <= MaxLength
               && value.IndexOfAny(Separators) < 0;
    }
}

/// <summary>
/// Applies <see cref="ItemGenres"/> to the request models, so an oversized list,
/// a too-long name or a name that still carries a separator is a 400 with the
/// field named instead of a database error or a silent truncation.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ItemGenresAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not IEnumerable<string> genres)
        {
            return false;
        }

        var count = 0;

        foreach (var genre in genres)
        {
            var trimmed = genre?.Trim();

            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }

            if (!ItemGenres.IsValidName(trimmed))
            {
                return false;
            }

            count++;

            if (count > ItemGenres.MaxGenres)
            {
                return false;
            }
        }

        return true;
    }

    public override string FormatErrorMessage(string name) =>
        $"{name} accepts at most {ItemGenres.MaxGenres} genres of " +
        $"{ItemGenres.MaxLength} characters each, one name per entry, without " +
        "commas, semicolons, pipes or line breaks.";
}
