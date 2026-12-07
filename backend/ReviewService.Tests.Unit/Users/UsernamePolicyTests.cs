using FluentAssertions;
using ReviewService.Application.Users;

namespace ReviewService.Tests.Unit.Users;

public class UsernamePolicyTests
{
    [Theory]
    [InlineData("alice", "alice")]
    [InlineData("Alice@Mail.com", "alice")]
    [InlineData("john.doe@mail.com", "johndoe")]
    [InlineData("  spaced@mail.com  ", "spaced")]
    public void SuggestFromEmail_ShouldBuildAValidHandleFromTheLocalPart(
        string email,
        string expected)
    {
        UsernamePolicy.SuggestFromEmail(email).Should().Be(expected);
    }

    [Theory]
    [InlineData("1user@mail.com")]
    [InlineData("_user@mail.com")]
    [InlineData("@mail.com")]
    public void SuggestFromEmail_ShouldProduceAHandleThatStartsWithALetter(string email)
    {
        var username = UsernamePolicy.SuggestFromEmail(email);

        UsernamePolicy.Validate(username).Should().BeNull();
        char.IsAsciiLetter(username[0]).Should().BeTrue();
    }

    [Fact]
    public void SuggestFromEmail_ShouldNeverReturnAReservedName()
    {
        UsernamePolicy.SuggestFromEmail("admin@mail.com").Should().NotBe("admin");
    }

    [Theory]
    [InlineData("ab@mail.com")]
    [InlineData("a@mail.com")]
    [InlineData("avery.very.long.local.part.that.exceeds.the.limit@mail.com")]
    [InlineData("9lives@mail.com")]
    [InlineData("john.doe+tag@mail.com")]
    [InlineData("!!!@mail.com")]
    public void SuggestFromEmail_WithAnAwkwardLocalPart_ShouldStillProduceAValidHandle(
        string email)
    {
        var username = UsernamePolicy.SuggestFromEmail(email);

        username.Length.Should().BeInRange(UsernamePolicy.MinLength, UsernamePolicy.MaxLength);
        char.IsAsciiLetter(username[0]).Should().BeTrue();
        UsernamePolicy.Validate(username).Should().BeNull();
    }

    [Theory]
    [InlineData("ali")]
    [InlineData("Alice_99")]
    [InlineData("a2345678901234567890")]
    public void Validate_WithAnAllowedHandle_ShouldReturnNull(string username)
    {
        UsernamePolicy.Validate(username).Should().BeNull();
    }

    [Theory]
    [InlineData("ab", "Username must be between 3 and 20 characters.")]
    [InlineData("a23456789012345678901", "Username must be between 3 and 20 characters.")]
    [InlineData("9alice", "Username must start with a letter and contain only letters, numbers, and underscores.")]
    [InlineData("ali ce", "Username must start with a letter and contain only letters, numbers, and underscores.")]
    [InlineData("ali-ce", "Username must start with a letter and contain only letters, numbers, and underscores.")]
    [InlineData("ali.ce", "Username must start with a letter and contain only letters, numbers, and underscores.")]
    public void Validate_WithADisallowedHandle_ShouldReturnAMessage(
        string username,
        string expectedMessage)
    {
        UsernamePolicy.Validate(username).Should().Be(expectedMessage);
    }

    [Theory]
    [InlineData("admin")]
    [InlineData("Admin")]
    [InlineData("  LOGIN  ")]
    [InlineData("deleted_7")]
    [InlineData("Deleted_123")]
    public void Validate_WithAReservedName_ShouldReturnTheEnglishMessage(string username)
    {
        UsernamePolicy.Validate(username).Should().Be("This username is not available.");
    }

    [Fact]
    public void SuggestFromEmail_ShouldNeverProduceTheDeletedPrefix()
    {
        var username = UsernamePolicy.SuggestFromEmail("deleted_7@mail.com");

        username.Should().NotStartWith(UsernamePolicy.DeletedPrefix);
        UsernamePolicy.Validate(username).Should().BeNull();
    }

    [Fact]
    public void WithSuffix_ShouldKeepTheResultWithinTheMaximumLength()
    {
        var baseName = new string('a', UsernamePolicy.MaxLength);

        var candidate = UsernamePolicy.WithSuffix(baseName, 12);

        candidate.Length.Should().BeLessThanOrEqualTo(UsernamePolicy.MaxLength);
        candidate.Should().EndWith("12");
        UsernamePolicy.Validate(candidate).Should().BeNull();
    }
}
