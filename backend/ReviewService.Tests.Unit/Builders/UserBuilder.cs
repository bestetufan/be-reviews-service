using ReviewService.Domain.Entities;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.Tests.Unit.Builders;

/// <summary>
/// Builds a valid <see cref="User"/>. Password material is fake; the tests that
/// care about it set the hash explicitly.
/// </summary>
internal sealed class UserBuilder
{
    private long _id;
    private string _username = "some username";
    private string _email = "some@email.com";
    private string _passwordHash = "some hash";
    private DateTimeOffset _createdAt = TestData.Timestamp;
    private DateTimeOffset? _updatedAt;
    private DateTimeOffset? _usernameChangedAt;
    private string? _imageUrl;
    private string _role = UserRole.User;
    private string _securityStamp = "some-security-stamp";

    public UserBuilder WithId(long id)
    {
        _id = id;
        return this;
    }

    public UserBuilder WithUsername(string username)
    {
        _username = username;
        return this;
    }

    public UserBuilder WithEmail(string email)
    {
        _email = email;
        return this;
    }

    public UserBuilder WithCreatedAt(DateTimeOffset createdAt)
    {
        _createdAt = createdAt;
        return this;
    }

    public UserBuilder WithPasswordHash(string passwordHash)
    {
        _passwordHash = passwordHash;
        return this;
    }

    public UserBuilder WithUpdatedAt(DateTimeOffset? updatedAt)
    {
        _updatedAt = updatedAt;
        return this;
    }

    public UserBuilder WithUsernameChangedAt(DateTimeOffset? usernameChangedAt)
    {
        _usernameChangedAt = usernameChangedAt;
        return this;
    }

    public UserBuilder WithImageUrl(string? imageUrl)
    {
        _imageUrl = imageUrl;
        return this;
    }

    public UserBuilder WithRole(string role)
    {
        _role = role;
        return this;
    }

    public UserBuilder WithSecurityStamp(string securityStamp)
    {
        _securityStamp = securityStamp;
        return this;
    }

    public User Build() => new()
    {
        Id = _id,
        Username = _username,
        Email = _email,
        PasswordHash = _passwordHash,
        Role = _role,
        SecurityStamp = _securityStamp,
        ImageUrl = _imageUrl,
        CreatedAt = _createdAt,
        UpdatedAt = _updatedAt,
        UsernameChangedAt = _usernameChangedAt
    };
}
