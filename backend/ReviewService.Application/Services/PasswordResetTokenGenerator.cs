namespace ReviewService.Application.Services;

/// <summary>
/// The token a user receives by e-mail. The token itself never reaches the
/// database; only <see cref="Hash"/> does.
/// </summary>
/// <remarks>
/// Password reset and e-mail activation share <see cref="SecureTokenGenerator"/>;
/// this type keeps the existing call sites of the reset flow unchanged.
/// </remarks>
public static class PasswordResetTokenGenerator
{
    /// <inheritdoc cref="SecureTokenGenerator.CreateToken"/>
    public static string CreateToken() => SecureTokenGenerator.CreateToken();

    /// <inheritdoc cref="SecureTokenGenerator.Hash"/>
    public static string Hash(string token) => SecureTokenGenerator.Hash(token);
}
