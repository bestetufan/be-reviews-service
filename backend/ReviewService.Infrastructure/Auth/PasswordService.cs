using System.Collections.Concurrent;
using ReviewService.Application.Services;

namespace ReviewService.Infrastructure.Auth;

public class PasswordService : IPasswordService
{
    /// <summary>
    /// The production bcrypt cost. It is a guard-railed constant because every
    /// stored hash carries its own factor; lowering it here would not re-hash
    /// existing passwords, it would only weaken new ones.
    /// </summary>
    public const int DefaultWorkFactor = 11;

    /// <summary>
    /// One dummy hash per work factor. It is only compared against, never
    /// stored on a user, so building it once per factor is enough.
    /// </summary>
    private static readonly ConcurrentDictionary<int, string> DummyHashes = new();

    private readonly int _workFactor;

    public PasswordService() : this(DefaultWorkFactor)
    {
    }

    /// <summary>
    /// Only the unit tests use this overload. They build the service with a low
    /// factor so bcrypt does not dominate their runtime; the assertions cover
    /// the surrounding logic, not the cost of the hash.
    /// </summary>
    internal PasswordService(int workFactor) => _workFactor = workFactor;

    public string Hash(string password) =>
        BCrypt.Net.BCrypt.EnhancedHashPassword(password, workFactor: _workFactor);

    public bool Verify(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.EnhancedVerify(password, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // A stored value that is not a bcrypt hash must fail closed instead
            // of turning a sign-in into a 500.
            return false;
        }
        catch (ArgumentException)
        {
            // EnhancedVerify reports some malformed inputs this way.
            return false;
        }
    }

    public void VerifyDummy(string password) =>
        BCrypt.Net.BCrypt.EnhancedVerify(password, DummyHash);

    /// <summary>
    /// Compared against when a username does not exist, so both failures take
    /// one bcrypt verification. It is never stored on a user.
    /// </summary>
    private string DummyHash => DummyHashes.GetOrAdd(
        _workFactor,
        static workFactor => BCrypt.Net.BCrypt.EnhancedHashPassword(
            "placeholder-that-never-authenticates",
            workFactor: workFactor));
}
