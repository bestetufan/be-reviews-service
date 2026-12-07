using System.Globalization;
using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ReviewService.API.ExceptionHandlers;
using ReviewService.API.Extensions;
using ReviewService.API.Services;
using ReviewService.Application;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var configuration = builder.Configuration;

var profileImageOptions = configuration
    .GetSection(ProfileImageOptions.SectionName)
    .Get<ProfileImageOptions>() ?? new ProfileImageOptions();

// Forwarded headers have to be trusted here, before the rate limiter reads the
// client address. The section stays off until a deployment names the proxy.
builder.Services.AddConfiguredForwardedHeaders(configuration);

// Use cases: every *Handler class in ReviewService.Application, registered by convention
builder.Services.AddApplication();

builder.Services.AddInfrastructure(builder.Environment);

// First administrator: the usernames in Admin:Usernames are promoted on start,
// so the seed (which runs after) can create them on a fresh database.
builder.Services.AddHostedService<AdminBootstrapHostedService>();

//Time Provider
builder.Services.AddSingleton(TimeProvider.System);

//Global Exception Handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var jwtKey = configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or too short. Set a random value of at least 32 bytes " +
        "(user-secrets locally, the Jwt__Key environment variable elsewhere).");
}

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = configuration["Jwt:Issuer"],
            ValidAudience = configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["jwtKey"]!))
        };

        // Refresh tokens are signed by the same key, so reject any token that is
        // not explicitly an access token. Without this check a long-lived refresh
        // token would authenticate ordinary requests as well.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                if (principal?.FindFirst(IJwtTokenService.TokenTypeClaim)?.Value !=
                    IJwtTokenService.AccessTokenType)
                {
                    context.Fail("The token is not an access token.");
                    return;
                }

                // JwtBearer maps inbound claims by default, so `nameid` arrives as
                // ClaimTypes.NameIdentifier - the same claim GetUserId() reads.
                var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
                var securityStamp = principal.FindFirst(IJwtTokenService.SecurityStampClaim)?.Value;

                if (!long.TryParse(userId, out var id) || string.IsNullOrEmpty(securityStamp))
                {
                    context.Fail("The token does not carry a session identity.");
                    return;
                }

                // Only the stamp column is selected: validating a request must not
                // load the password hash or the profile.
                var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var storedStamp = await users.GetSecurityStampAsync(id, context.HttpContext.RequestAborted);

                // A password reset or a role change rotates the stamp, which ends
                // every session issued before it instead of waiting for the access
                // token to expire.
                if (!SecurityStampComparer.Matches(securityStamp, storedStamp))
                {
                    context.Fail("The session is no longer valid.");
                }
            }
        };
    });

// Every anonymous credential endpoint answers to a fixed window per client IP:
// five requests per fifteen minutes by default. The windows are separate per
// policy, so a reset attempt, an activation attempt, a resend request and a
// registration each keep their own allowance instead of spending one another's.
// Behind a reverse proxy, the ForwardedHeaders section has to name the proxy
// and UseForwardedHeaders has to run first; otherwise every request arrives
// with the proxy's address and all clients share one partition.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // A rejected caller learns when the window reopens: the client keeps the
    // submit button disabled for that long instead of guessing at a delay.
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return ValueTask.CompletedTask;
    };

    void AddPerClientPolicy(string name)
    {
        options.AddPolicy(name, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("RateLimiting:PermitLimit", 5),
                    Window = TimeSpan.FromSeconds(configuration.GetValue("RateLimiting:WindowSeconds", 900)),
                    QueueLimit = 0
                }));
    }

    AddPerClientPolicy("password-reset");
    AddPerClientPolicy("email-verification");
    AddPerClientPolicy("email-verification-resend");
    AddPerClientPolicy("user-registration");
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseSwaggerUI(options => { options.SwaggerEndpoint("/swagger/v1/swagger.json", "My API"); });
}

app.UseExceptionHandler();

// Replace the proxy address with the forwarded client address before anything
// downstream reads Connection.RemoteIpAddress, above all the rate limiter.
app.UseForwardedHeaders();

// Uploaded profile photos are public: a browser loads them directly from the
// URL stored on the user, so no access token is attached to the request.
Directory.CreateDirectory(profileImageOptions.Directory);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(profileImageOptions.Directory),
    RequestPath = $"/{profileImageOptions.RequestPath.Trim('/')}"
});

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.Run();

// The integration tests boot this entry point with WebApplicationFactory, which
// needs a type they can reference.
public partial class Program
{
}