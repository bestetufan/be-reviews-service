using FluentAssertions;
using ReviewService.Infrastructure.Auth;

namespace ReviewService.Tests.Unit.Services;

public class PasswordServiceTests
{
    private const string Password = "password";

    // The production factor (11) would spend ~170 ms per bcrypt call and these
    // tests assert behaviour, not cost. One test below pins the real default.
    private readonly PasswordService _sut = new(workFactor: 4);

    [Fact]
    public void Hash_WithThePublicConstructor_ShouldUseTheProductionWorkFactor()
    {
        var hash = new PasswordService().Hash(Password);

        PasswordService.DefaultWorkFactor.Should().Be(11);
        hash.Should().StartWith("$2a$11$");
    }

    [Fact]
    public void Hash_WithTheSamePasswordTwice_ShouldProduceDifferentHashes()
    {
        var first = _sut.Hash(Password);
        var second = _sut.Hash(Password);

        second.Should().NotBe(first);
    }

    [Fact]
    public void Verify_WithAWrongPassword_ShouldReturnFalse()
    {
        var hash = _sut.Hash(Password);

        _sut.Verify("not-the-password", hash).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-bcrypt-hash")]
    [InlineData("$2a$11$")]
    public void Verify_WithAMalformedHash_ShouldReturnFalseWithoutThrowing(string hash)
    {
        Action act = () => _sut.Verify(Password, hash).Should().BeFalse();

        act.Should().NotThrow();
    }

    [Fact]
    public void VerifyDummy_ShouldRunWithoutThrowing()
    {
        Action act = () => _sut.VerifyDummy(Password);

        act.Should().NotThrow();
    }
}
