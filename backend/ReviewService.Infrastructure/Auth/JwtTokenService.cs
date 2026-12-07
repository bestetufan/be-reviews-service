using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Services;
using JwtRegisteredClaimNames = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;

namespace ReviewService.Infrastructure.Auth;

public class JwtTokenService : IJwtTokenService
{
    private const int DefaultAccessTokenMinutes = 60;

    private const long RefreshTokenLifetimeSeconds = 7 * 24 * 3600;

    private readonly IConfiguration _configuration;
    private readonly long _accessTokenLifetimeSeconds;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;

        // The lifetime is configuration, not a constant: deployments can shorten
        // or lengthen the access token without a code change.
        var accessTokenMinutes = configuration.GetValue(
            "Jwt:AccessTokenMinutes",
            DefaultAccessTokenMinutes);

        _accessTokenLifetimeSeconds = accessTokenMinutes * 60L;
    }

    public AuthTokens GenerateTokens(User user) =>
        GenerateTokens(user.Id, user.Email, user.Role, user.SecurityStamp);

    public RefreshTokenIdentity ReadRefreshTokenIdentity(string refreshToken)
    {
        var principal = ValidateRefreshToken(refreshToken);

        var userId = principal.FindFirst(JwtRegisteredClaimNames.NameId)?.Value;
        var securityStamp = principal.FindFirst(IJwtTokenService.SecurityStampClaim)?.Value;

        if (!long.TryParse(userId, out var id) || string.IsNullOrEmpty(securityStamp))
        {
            throw new InvalidRefreshTokenException();
        }

        return new RefreshTokenIdentity(id, securityStamp);
    }

    private AuthTokens GenerateTokens(
        long userId,
        string email,
        string role,
        string securityStamp) =>
        new(
            GenerateToken(userId, email, role, securityStamp, IJwtTokenService.AccessTokenType, _accessTokenLifetimeSeconds),
            GenerateToken(userId, email, role, securityStamp, IJwtTokenService.RefreshTokenType, RefreshTokenLifetimeSeconds));

    private string GenerateToken(
        long userId,
        string email,
        string role,
        string securityStamp,
        string tokenType,
        long lifetimeSeconds)
    {
        // The token identifies the account by its immutable id. The username is
        // a changeable handle, so it is not a claim; clients read it from
        // /users/me when they need a display name.
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.NameId, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // The short "role" name is what the token carries and what the client
            // decodes; ASP.NET maps it to ClaimTypes.Role on the way in, which is
            // the claim `[Authorize(Roles = ...)]` looks for.
            new Claim(IJwtTokenService.RoleClaim, role),
            // The stamp is compared with the stored value on every request and
            // refresh, so a reset or a role change can end a session early.
            new Claim(IJwtTokenService.SecurityStampClaim, securityStamp),
            new Claim(IJwtTokenService.TokenTypeClaim, tokenType)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expires = DateTimeOffset.UtcNow.AddSeconds(lifetimeSeconds).UtcDateTime;

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private ClaimsPrincipal ValidateRefreshToken(string refreshToken)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

            var principal = handler.ValidateToken(refreshToken, CreateValidationParameters(), out _);

            // An access token is signed with the same key, so only the token type
            // separates a credential the API accepts on any request from one that
            // may only be exchanged for a new pair.
            if (principal.FindFirst(IJwtTokenService.TokenTypeClaim)?.Value != IJwtTokenService.RefreshTokenType)
            {
                throw new InvalidRefreshTokenException();
            }

            return principal;
        }
        catch (InvalidRefreshTokenException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Any failure while validating the token means the credential cannot be
            // used. The token library throws several unrelated exception types for
            // malformed, unsigned, expired, and foreign tokens, so map them all to
            // one 401 answer instead of leaking the failure mode.
            throw new InvalidRefreshTokenException(InvalidRefreshTokenException.DefaultMessage, exception);
        }
    }

    private TokenValidationParameters CreateValidationParameters() =>
        new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = _configuration["Jwt:Issuer"],
            ValidAudience = _configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!))
        };
}
