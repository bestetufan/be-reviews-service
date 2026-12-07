using System.Security.Cryptography;
using System.Text;

namespace ReviewService.Application.Services;

/// <summary>
/// A token a user receives by e-mail. The token itself never reaches the
/// database; only <see cref="Hash"/> does. The scheme is shared by the password
/// reset and the e-mail activation flow: 32 random bytes, base64url encoded,
/// stored as a lowercase hexadecimal SHA-256 hash.
/// </summary>
public static class SecureTokenGenerator
{
    private const int TokenSizeInBytes = 32;

    /// <summary>
    /// 32 random bytes, base64url encoded without padding. The alphabet is safe
    /// inside a URL query string and inside an HTML attribute.
    /// </summary>
    public static string CreateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenSizeInBytes);

        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    /// <summary>
    /// Lowercase hexadecimal SHA-256. A plain hash is enough here because the
    /// token is 256 bits of randomness, not a guessable password. The hash is
    /// what the unique index on the token column stores, so the row is found
    /// directly by <c>TokenHash</c>.
    /// </summary>
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)))
            .ToLowerInvariant();
}
