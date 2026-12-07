using System.Security.Cryptography;
using System.Text;

namespace ReviewService.Application.Services;

/// <summary>
/// Compares a security stamp from a token with the one stored on the user.
/// Fixed-time comparison keeps the check from leaking how many leading
/// characters matched, and a missing value on either side never matches.
/// </summary>
public static class SecurityStampComparer
{
    public static bool Matches(string? expected, string? actual)
    {
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(actual))
        {
            return false;
        }

        var left = Encoding.UTF8.GetBytes(expected);
        var right = Encoding.UTF8.GetBytes(actual);

        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }
}
