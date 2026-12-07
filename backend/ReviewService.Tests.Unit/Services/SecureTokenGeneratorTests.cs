using FluentAssertions;
using ReviewService.Application.Services;

namespace ReviewService.Tests.Unit.Services;

public class SecureTokenGeneratorTests
{
    [Fact]
    public void CreateToken_ShouldReturnUrlSafeRandomness()
    {
        var first = SecureTokenGenerator.CreateToken();
        var second = SecureTokenGenerator.CreateToken();

        first.Should().NotBe(second);
        first.Should().MatchRegex("^[A-Za-z0-9_-]+$");
        // 32 bytes in base64url without padding is 43 characters.
        first.Should().HaveLength(43);
    }

    [Fact]
    public void Hash_ShouldBeLowercaseHexSha256OfTheToken()
    {
        var token = SecureTokenGenerator.CreateToken();

        var hash = SecureTokenGenerator.Hash(token);

        hash.Should().MatchRegex("^[0-9a-f]{64}$");
        hash.Should().Be(SecureTokenGenerator.Hash(token));
        hash.Should().NotBe(SecureTokenGenerator.Hash(SecureTokenGenerator.CreateToken()));
    }

    [Fact]
    public void PasswordResetTokenGenerator_ShouldUseTheSameScheme()
    {
        var token = PasswordResetTokenGenerator.CreateToken();

        PasswordResetTokenGenerator.Hash(token)
            .Should().Be(SecureTokenGenerator.Hash(token));
    }
}
