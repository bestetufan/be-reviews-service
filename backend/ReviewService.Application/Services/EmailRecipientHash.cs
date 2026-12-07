using System.Security.Cryptography;
using System.Text;

namespace ReviewService.Application.Services;

/// <summary>
/// A short, stable identifier for a recipient in logs. The same normalized
/// address always produces the same value, but the address cannot be read back.
/// </summary>
public static class EmailRecipientHash
{
    private const int Length = 12;

    public static string Of(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return "(unknown)";
        }

        var normalized = address.Trim().ToLowerInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));

        return Convert.ToHexString(hash)[..Length].ToLowerInvariant();
    }
}
