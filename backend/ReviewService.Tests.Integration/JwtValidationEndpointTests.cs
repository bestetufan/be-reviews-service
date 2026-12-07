using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.IdentityModel.Tokens;

namespace ReviewService.Tests.Integration;

/// <summary>
/// The authenticated pipeline has to reject every credential that is not a
/// current, correctly signed access token. Each test mints one bad token and
/// sends it to a protected endpoint, so the failure goes through the real
/// JwtBearer handler instead of a unit-level validator.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public class JwtValidationEndpointTests
{
    // The same throwaway values ReviewServiceApiFactory puts in the process
    // environment before the API reads its JWT settings.
    private const string Key =
        "ZpBqKskmaXUJL2DJVkGLHbZpl7cNL9isbMbU89WAUZgjJEqDZbKMhY8smhE89mhW";

    private const string Issuer = "https://integration.test";

    private const string Audience = "https://integration.test";

    private const string ProtectedEndpoint = "/users/me";

    private readonly PostgresFixture _postgresFixture;

    public JwtValidationEndpointTests(PostgresFixture postgresFixture)
    {
        _postgresFixture = postgresFixture;
    }

    [Fact]
    public async Task ExpiredAccessToken_ShouldReturnUnauthorized()
    {
        var token = CreateToken(DateTime.UtcNow.AddMinutes(-10));

        var response = await SendAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessTokenSignedWithAnotherKey_ShouldReturnUnauthorized()
    {
        var token = CreateToken(
            DateTime.UtcNow.AddHours(1),
            signingKey: "another-signing-key-that-is-long-enough-for-hs256-1234567890");

        var response = await SendAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessTokenWithTheWrongIssuer_ShouldReturnUnauthorized()
    {
        var token = CreateToken(
            DateTime.UtcNow.AddHours(1),
            issuer: "https://someone-else.test");

        var response = await SendAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessTokenWithTheWrongAudience_ShouldReturnUnauthorized()
    {
        var token = CreateToken(
            DateTime.UtcNow.AddHours(1),
            audience: "https://someone-else.test");

        var response = await SendAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RefreshTokenAsABearerToken_ShouldReturnUnauthorized()
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var anonymous = factory.CreateClient();

        var login = await anonymous.PostAsJsonAsync("/users/login", new
        {
            email = ReviewServiceApiFactory.AdminEmail,
            password = ReviewServiceApiFactory.AdminPassword
        });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.RefreshToken);

        var response = await client.GetAsync(ProtectedEndpoint);

        // The refresh token carries the same signature and issuer, so only the
        // token_type claim keeps it out of the request pipeline.
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UnsignedAlgNoneToken_ShouldReturnUnauthorized()
    {
        var token = CreateUnsignedToken();

        var response = await SendAsync(token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<HttpResponseMessage> SendAsync(string token)
    {
        using var factory = new ReviewServiceApiFactory(_postgresFixture);
        await factory.InitializeDatabaseAsync();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await client.GetAsync(ProtectedEndpoint);
    }

    private static string CreateToken(
        DateTime expires,
        string issuer = Issuer,
        string audience = Audience,
        string signingKey = Key)
    {
        var claims = new[]
        {
            new Claim("nameid", "1"),
            new Claim("sub", "1"),
            new Claim("email", "nobody@integration.test"),
            new Claim("jti", Guid.NewGuid().ToString()),
            new Claim("role", "User"),
            new Claim("sstamp", "stamp"),
            new Claim("token_type", "access")
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string CreateUnsignedToken()
    {
        var header = Base64UrlEncode("""{"alg":"none","typ":"JWT"}""");

        var payload = Base64UrlEncode(JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["iss"] = Issuer,
            ["aud"] = Audience,
            ["sub"] = "1",
            ["nameid"] = "1",
            ["email"] = "nobody@integration.test",
            ["role"] = "User",
            ["sstamp"] = "stamp",
            ["token_type"] = "access",
            ["exp"] = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds()
        }));

        // An empty signature segment is what an alg:none token looks like.
        return $"{header}.{payload}.";
    }

    private static string Base64UrlEncode(string value) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private sealed record LoginResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken);
}
