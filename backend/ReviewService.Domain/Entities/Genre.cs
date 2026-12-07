using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Text;

namespace ReviewService.Domain.Entities;

/// <summary>
/// A genre shared by any number of items. The display name keeps the casing the
/// administrator first used, while <see cref="NormalizedName"/> is the unique
/// key: "Sci-Fi" and "sci-fi" are the same genre, not two.
/// </summary>
[Table("genre")]
public class Genre
{
    public const int MaxNameLength = 30;

    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Id { get; init; }

    [Required]
    [MaxLength(MaxNameLength)]
    public required string Name { get; set; }

    [Required]
    [MaxLength(MaxNameLength)]
    public required string NormalizedName { get; set; }

    public ICollection<ItemGenre> ItemGenres { get; set; } = [];

    /// <summary>
    /// The case- and accent-insensitive form used for uniqueness and lookup.
    /// </summary>
    public static string NormalizeName(string name)
    {
        var decomposed = name.Trim()
            .Replace('ı', 'i')
            .Replace('İ', 'I')
            .Normalize(NormalizationForm.FormD);
        var normalized = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) is
                UnicodeCategory.NonSpacingMark or
                UnicodeCategory.SpacingCombiningMark or
                UnicodeCategory.EnclosingMark)
            {
                continue;
            }

            normalized.Append(char.ToLowerInvariant(character));
        }

        return normalized.ToString();
    }
}
