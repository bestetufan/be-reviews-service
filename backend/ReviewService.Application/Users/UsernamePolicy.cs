using System.Globalization;
using System.Text.RegularExpressions;

namespace ReviewService.Application.Users;

/// <summary>
/// Usernames are the public handle: the first segment of the profile URL and the
/// name shown next to a review. Matching ignores case, so "Alice" and "alice"
/// are the same handle. The rules here are the single source of truth for both
/// registration-time generation and the change endpoint.
/// </summary>
public static partial class UsernamePolicy
{
    public const int MinLength = 3;

    public const int MaxLength = 20;

    public const int CooldownDays = 30;

    /// <summary>
    /// Handles starting with this prefix are reserved for tombstoned accounts.
    /// The deletion flow renames the row to <c>deleted_&lt;id&gt;</c>, and a later
    /// registration must not be able to claim that handle back.
    /// </summary>
    public const string DeletedPrefix = "deleted_";

    /// <summary>
    /// Names that would be captured by a top-level frontend route or that look
    /// like an official account. Matching ignores case because the URL router
    /// treats those names as reserved regardless of casing.
    /// </summary>
    private static readonly HashSet<string> Forbidden = new(StringComparer.OrdinalIgnoreCase)
    {
        "_next",
        "admin",
        "administrator",
        "api",
        "auth",
        "credits",
        "favicon.ico",
        "forgot-password",
        "help",
        "items",
        "lists",
        "login",
        "me",
        "moderator",
        "preferences",
        "profile",
        "register",
        "reset-password",
        "reviews",
        "root",
        "session-expired",
        "settings",
        "support",
        "system",
        "user",
        "users",
        "watchlist"
    };

    /// <summary>
    /// A handle starts with a letter and then carries letters, digits or
    /// underscores only. 3-20 characters, measured after trimming.
    /// </summary>
    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*$")]
    private static partial Regex AllowedPattern();

    /// <summary>
    /// Returns a client-facing message when the handle is not acceptable, or
    /// null when it is. The caller trims before storing.
    /// </summary>
    public static string? Validate(string username)
    {
        var value = username.Trim();

        if (value.Length is < MinLength or > MaxLength)
        {
            return $"Username must be between {MinLength} and {MaxLength} characters.";
        }

        if (!AllowedPattern().IsMatch(value))
        {
            return "Username must start with a letter and contain only letters, numbers, and underscores.";
        }

        if (value.StartsWith(DeletedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return "This username is not available.";
        }

        if (Forbidden.Contains(value))
        {
            return "This username is not available.";
        }

        return null;
    }

    /// <summary>
    /// Registration no longer asks for a handle, so one is derived from the
    /// e-mail local part. The result is a valid candidate; uniqueness is settled
    /// against the database by the repository.
    /// </summary>
    public static string SuggestFromEmail(string email)
    {
        var localPart = email.Split('@', 2)[0];
        var cleaned = new string(localPart
            .ToLowerInvariant()
            .Where(character => char.IsAsciiLetterOrDigit(character) || character == '_')
            .ToArray());

        if (cleaned.Length == 0)
        {
            cleaned = "user";
        }

        if (!char.IsAsciiLetter(cleaned[0]))
        {
            cleaned = $"user_{cleaned}";
        }

        if (cleaned.Length < MinLength)
        {
            cleaned += "_user";
        }

        cleaned = cleaned[..Math.Min(cleaned.Length, MaxLength)];

        var reserved = Forbidden.Contains(cleaned)
            || cleaned.StartsWith(DeletedPrefix, StringComparison.OrdinalIgnoreCase);

        return reserved
            ? $"user_{cleaned}"[..Math.Min($"user_{cleaned}".Length, MaxLength)]
            : cleaned;
    }

    /// <summary>
    /// The first candidate is the base name; later attempts append a counter and
    /// shorten the base so the result never exceeds <see cref="MaxLength"/>.
    /// </summary>
    public static string WithSuffix(string baseName, int attempt)
    {
        if (attempt <= 0)
        {
            return baseName;
        }

        var suffix = attempt.ToString(CultureInfo.InvariantCulture);
        var room = MaxLength - suffix.Length;
        var prefix = baseName.Length > room ? baseName[..room] : baseName;

        if (prefix.Length < MinLength)
        {
            prefix = "user";
        }

        return prefix + suffix;
    }
}
