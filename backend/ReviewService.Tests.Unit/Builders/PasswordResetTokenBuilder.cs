using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Unit.Builders;

internal sealed class PasswordResetTokenBuilder
{
    private long _id;
    private long _userId = 1;
    private string _tokenHash = "some-token-hash";
    private DateTime _expiresAt = TestData.Timestamp.AddMinutes(30).UtcDateTime;
    private DateTimeOffset? _usedAt;
    private DateTimeOffset _createdAt = TestData.Timestamp;

    public PasswordResetTokenBuilder WithId(long id)
    {
        _id = id;
        return this;
    }

    public PasswordResetTokenBuilder ForUser(long userId)
    {
        _userId = userId;
        return this;
    }

    public PasswordResetTokenBuilder WithTokenHash(string tokenHash)
    {
        _tokenHash = tokenHash;
        return this;
    }

    public PasswordResetTokenBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public PasswordResetTokenBuilder WithExpiresAt(DateTime expiresAt)
    {
        _expiresAt = expiresAt;
        return this;
    }

    public PasswordResetTokenBuilder WithUsedAt(DateTimeOffset? usedAt)
    {
        _usedAt = usedAt;
        return this;
    }

    public PasswordResetToken Build() => new()
    {
        Id = _id,
        UserId = _userId,
        TokenHash = _tokenHash,
        CreatedAt = _createdAt,
        ExpiresAt = _expiresAt,
        UsedAt = _usedAt
    };
}
