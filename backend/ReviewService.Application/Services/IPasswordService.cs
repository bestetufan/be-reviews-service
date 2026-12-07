namespace ReviewService.Application.Services;

/// <summary>
/// The only place that knows how passwords are hashed and compared. Hashes are
/// bcrypt; the salt lives inside the hash, so no separate salt or pepper is
/// stored or configured.
/// </summary>
public interface IPasswordService
{
    /// <summary>Hashes a new password with bcrypt.</summary>
    string Hash(string password);

    /// <summary>
    /// Compares the password with the stored bcrypt hash and returns false when
    /// the stored value is not a valid hash instead of throwing.
    /// </summary>
    bool Verify(string password, string hash);

    /// <summary>
    /// Performs the same bcrypt work as a real verification without a user, so
    /// an unknown username costs the same as a wrong password.
    /// </summary>
    void VerifyDummy(string password);
}
