using FluentAssertions;
using ReviewService.Infrastructure.Email;

namespace ReviewService.Tests.Unit.Services;

public class EmailRecipientMaskTests
{
    [Theory]
    [InlineData("recipient@example.test", "r***@example.test")]
    [InlineData("a@example.test", "a***@example.test")]
    [InlineData("  spaced@example.test  ", "s***@example.test")]
    public void Mask_ShouldKeepTheFirstCharacterAndTheDomain(string address, string expected)
    {
        EmailRecipientMask.Mask(address).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Mask_WithoutAnAddress_ShouldHideIt(string? address)
    {
        EmailRecipientMask.Mask(address).Should().Be("(unknown)");
    }

    [Theory]
    [InlineData("not-an-address")]
    [InlineData("@example.test")]
    [InlineData("local@")]
    public void Mask_WithoutACompleteAddress_ShouldHideIt(string address)
    {
        EmailRecipientMask.Mask(address).Should().Be("***");
    }

    [Fact]
    public void Mask_ShouldNeverReturnTheFullLocalPart()
    {
        var masked = EmailRecipientMask.Mask("recipient@example.test");

        masked.Should().NotContain("recipient");
        masked.Should().Contain("@example.test");
    }
}
