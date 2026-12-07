using System.Security.Claims;
using FluentAssertions;
using ReviewService.API.Extensions;

namespace ReviewService.Tests.Unit.Api;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_WithoutNameIdentifierClaim_ShouldThrowArgumentNullException()
    {
        var principal = PrincipalWith(new Claim(ClaimTypes.Name, "alice"));

        Action act = () => principal.GetUserId();

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("userId");
    }

    [Fact]
    public void GetUserId_WithNonNumericClaim_ShouldThrowFormatException()
    {
        var principal = PrincipalWith(new Claim(ClaimTypes.NameIdentifier, "not-a-number"));

        Action act = () => principal.GetUserId();

        act.Should().Throw<FormatException>();
    }

    private static ClaimsPrincipal PrincipalWith(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "mock auth"));
}
