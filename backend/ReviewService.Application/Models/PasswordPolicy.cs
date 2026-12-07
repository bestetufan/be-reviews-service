namespace ReviewService.Application.Models;

/// <summary>
/// The password policy, shared by registration and sign-in so the two can never
/// disagree about what a usable password is.
/// </summary>
/// <remarks>
/// <see cref="RegisterViewModel"/> enforces both bounds. <see cref="LoginViewModel"/>
/// only enforces <see cref="MaxLength"/>: rejecting a stored password for being
/// shorter than <see cref="MinLength"/> would lock out accounts created before
/// this policy existed, and the user has no way to fix that from the sign-in form.
/// </remarks>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    public const int MaxLength = 64;

    public const string Requirements = "Passwords must be between 8 and 64 characters.";
}
