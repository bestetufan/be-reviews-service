using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Services;
using ReviewService.Domain.Models;
using ReviewService.Infrastructure.Auth;

namespace ReviewService.Tests.Unit.Services;

public class JwtTokenServiceTests
{
    private const string Issuer = "review-service";
    private const string Audience = "review-app";
    private const string Key = "super-secret-key-for-unit-tests-123456";

    private readonly JwtTokenService _sut = new(CreateConfiguration());

    [Fact]
    public void GenerateTokens_ShouldIdentifyTheUserByIdAndNotCarryTheChangeableHandle()
    {
        var user = NewUser();

        var tokens = _sut.GenerateTokens(user);
        var principal = Validate(tokens.AccessToken);

        principal.FindFirst("nameid")!.Value.Should().Be("7");
        principal.FindFirst("sub")!.Value.Should().Be("7");
        principal.FindFirst("email")!.Value.Should().Be("alice@mail.com");
        principal.FindFirst("jti")!.Value.Should().NotBeNullOrWhiteSpace();

        // The username is a changeable handle, so a stale token must not keep
        // asserting the old one.
        principal.FindFirst("name").Should().BeNull();
    }

    [Fact]
    public void GenerateTokens_ShouldMarkOneTokenAsAccessAndTheOtherAsRefresh()
    {
        var tokens = _sut.GenerateTokens(NewUser());

        Validate(tokens.AccessToken).FindFirst(IJwtTokenService.TokenTypeClaim)!.Value
            .Should().Be(IJwtTokenService.AccessTokenType);
        Validate(tokens.RefreshToken).FindFirst(IJwtTokenService.TokenTypeClaim)!.Value
            .Should().Be(IJwtTokenService.RefreshTokenType);
        tokens.RefreshToken.Should().NotBe(tokens.AccessToken);
    }

    [Fact]
    public void GenerateTokens_ShouldCarryTheUserRole()
    {
        var user = NewUser();
        user.Role = UserRole.Admin;

        var access = Validate(_sut.GenerateTokens(user).AccessToken);

        access.FindFirst(IJwtTokenService.RoleClaim)!.Value.Should().Be(UserRole.Admin);
    }

    [Fact]
    public void GenerateTokens_AccessTokenShouldBeValidForOneHour()
    {
        var before = DateTime.UtcNow;

        var tokens = _sut.GenerateTokens(NewUser());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokens.AccessToken);

        jwt.ValidTo.Should().BeCloseTo(before.AddHours(1), TimeSpan.FromMinutes(2));
        jwt.Issuer.Should().Be(Issuer);
        jwt.Audiences.Should().Contain(Audience);
        jwt.SignatureAlgorithm.Should().Be(SecurityAlgorithms.HmacSha256);
    }

    [Fact]
    public void GenerateTokens_ShouldReadTheAccessLifetimeFromConfiguration()
    {
        var configured = new JwtTokenService(CreateConfiguration(accessTokenMinutes: 30));
        var before = DateTime.UtcNow;

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(
            configured.GenerateTokens(NewUser()).AccessToken);

        jwt.ValidTo.Should().BeCloseTo(before.AddMinutes(30), TimeSpan.FromMinutes(2));
    }

    [Fact]
    public void GenerateTokens_RefreshTokenShouldOutliveTheAccessToken()
    {
        var before = DateTime.UtcNow;

        var tokens = _sut.GenerateTokens(NewUser());
        var access = new JwtSecurityTokenHandler().ReadJwtToken(tokens.AccessToken);
        var refresh = new JwtSecurityTokenHandler().ReadJwtToken(tokens.RefreshToken);

        refresh.ValidTo.Should().BeCloseTo(before.AddDays(7), TimeSpan.FromMinutes(2));
        refresh.ValidTo.Should().BeAfter(access.ValidTo);
    }

    [Fact]
    public void GenerateTokens_CalledTwice_ShouldProduceDifferentTokens()
    {
        var user = NewUser();

        var first = _sut.GenerateTokens(user);
        var second = _sut.GenerateTokens(user);

        second.AccessToken.Should().NotBe(first.AccessToken);
        second.RefreshToken.Should().NotBe(first.RefreshToken);
        Validate(second.AccessToken).FindFirst("jti")!.Value
            .Should().NotBe(Validate(first.AccessToken).FindFirst("jti")!.Value);
    }

    [Fact]
    public void GenerateTokens_ShouldCarryTheSecurityStamp()
    {
        var user = NewUser();

        var access = Validate(_sut.GenerateTokens(user).AccessToken);

        access.FindFirst(IJwtTokenService.SecurityStampClaim)!.Value.Should().Be(user.SecurityStamp);
    }

    [Fact]
    public void ReadRefreshTokenIdentity_WithRefreshToken_ShouldReturnTheUserIdAndStamp()
    {
        var user = NewUser();

        var tokens = _sut.GenerateTokens(user);
        var identity = _sut.ReadRefreshTokenIdentity(tokens.RefreshToken);

        identity.UserId.Should().Be(7);
        identity.SecurityStamp.Should().Be(user.SecurityStamp);
    }

    [Fact]
    public void ReadRefreshTokenIdentity_WithAccessToken_ShouldThrowInvalidRefreshTokenException()
    {
        var tokens = _sut.GenerateTokens(NewUser());

        var action = () => _sut.ReadRefreshTokenIdentity(tokens.AccessToken);

        action.Should().Throw<InvalidRefreshTokenException>()
            .WithMessage(InvalidRefreshTokenException.DefaultMessage);
    }

    [Fact]
    public void ReadRefreshTokenIdentity_WithMalformedToken_ShouldThrowInvalidRefreshTokenException()
    {
        var action = () => _sut.ReadRefreshTokenIdentity("not-a-token");

        action.Should().Throw<InvalidRefreshTokenException>();
    }

    [Fact]
    public void ReadRefreshTokenIdentity_WithExpiredRefreshToken_ShouldThrowInvalidRefreshTokenException()
    {
        var expired = CreateToken(DateTime.UtcNow.AddMinutes(-10));

        var action = () => _sut.ReadRefreshTokenIdentity(expired);

        action.Should().Throw<InvalidRefreshTokenException>();
    }

    [Fact]
    public void ReadRefreshTokenIdentity_WithoutASecurityStamp_ShouldThrowInvalidRefreshTokenException()
    {
        var token = CreateToken(DateTime.UtcNow.AddHours(1), includeSecurityStamp: false);

        var action = () => _sut.ReadRefreshTokenIdentity(token);

        action.Should().Throw<InvalidRefreshTokenException>();
    }

    private static string CreateToken(DateTime expires, bool includeSecurityStamp = true)
    {
        var claims = new List<Claim>
        {
            new("nameid", "7"),
            new("name", "alice"),
            new("email", "alice@mail.com"),
            new("sub", "7"),
            new("jti", Guid.NewGuid().ToString()),
            new(IJwtTokenService.TokenTypeClaim, IJwtTokenService.RefreshTokenType)
        };

        if (includeSecurityStamp)
        {
            claims.Add(new Claim(IJwtTokenService.SecurityStampClaim, "stamp"));
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static ClaimsPrincipal Validate(string token)
    {
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        return handler.ValidateToken(token, parameters, out _);
    }

    private static IConfiguration CreateConfiguration(int accessTokenMinutes = 60) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = Key,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:AccessTokenMinutes"] = accessTokenMinutes.ToString()
            })
            .Build();

    private static User NewUser() => new()
    {
        Id = 7,
        Username = "alice",
        Email = "alice@mail.com",
        PasswordHash = "hash",
        SecurityStamp = "stamp-7",
        CreatedAt = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero)
    };
}
