using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Domain.Models;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Auth;
using ReviewService.Infrastructure.Email;

namespace ReviewService.Tests.Integration;

/// <summary>
/// Boots the API exactly as it runs in production — controllers, authentication,
/// the exception handler, the real repositories and handlers, backed by the
/// PostgreSQL Testcontainers instance shared by the integration test collection.
/// </summary>
public sealed class ReviewServiceApiFactory : WebApplicationFactory<Program>
{
    public const string AdminUsername = "integration-admin";

    public const string AdminPassword = "Integration123!";

    /// <summary>
    /// Where the reset mail points. A test reads the token back out of the link,
    /// so it has to be a stable, absolute address.
    /// </summary>
    public const string FrontendBaseUrl = "https://frontend.integration.test";

    public const string AdminEmail = "admin@integration.test";

    private readonly PostgresFixture _postgresFixture;

    public RegistrationRaceInterceptor RegistrationRaceInterceptor { get; } = new();

    /// <summary>
    /// The rate limiter and the hourly e-mail budget are read from the
    /// environment while the entry point registers services, before
    /// <c>ConfigureAppConfiguration</c> would apply. Defaults keep them out of
    /// the way of the tests that do not exercise them; the tests that do pass a
    /// lower value and get a factory of their own.
    /// </summary>
    public ReviewServiceApiFactory(
        PostgresFixture postgresFixture,
        int permitLimit = 1000,
        int emailHourlyLimit = 3,
        int verificationHourlyLimit = 3)
    {
        _postgresFixture = postgresFixture;

        Environment.SetEnvironmentVariable(
            "RateLimiting__PermitLimit",
            permitLimit.ToString(CultureInfo.InvariantCulture));
        Environment.SetEnvironmentVariable(
            "PasswordReset__EmailHourlyLimit",
            emailHourlyLimit.ToString(CultureInfo.InvariantCulture));
        Environment.SetEnvironmentVariable(
            "EmailVerification__EmailHourlyLimit",
            verificationHourlyLimit.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// The reset mail a test can read back without a transport, a mail server or
    /// waiting for the background dispatcher.
    /// </summary>
    public RecordingEmailQueue RecordedEmails =>
        Services.GetRequiredService<RecordingEmailQueue>();

    public Task WaitForPasswordResetRequestsAsync(CancellationToken ct = default) =>
        Services.GetRequiredService<ChannelPasswordResetRequestQueue>()
            .WaitUntilDrainedAsync(ct);

    public Task WaitForEmailVerificationRequestsAsync(CancellationToken ct = default) =>
        Services.GetRequiredService<ChannelEmailVerificationRequestQueue>()
            .WaitUntilDrainedAsync(ct);

    /// <summary>
    /// Marks an address as confirmed, the way clicking the activation link
    /// would. Registration now starts unconfirmed, and the sign-in refuses such
    /// an account, so a test that only needs a signed-in user calls this right
    /// after registering.
    /// </summary>
    public async Task ConfirmEmailAsync(string email, CancellationToken ct = default)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();

        await context.Users
            .Where(q => q.Email == email)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(q => q.IsEmailConfirmed, true),
                ct);
    }

    /// <summary>
    /// The API reads <c>Jwt:Key</c> while it registers services, before
    /// <see cref="WebApplicationFactory{TEntryPoint}"/> applies
    /// <c>ConfigureAppConfiguration</c>, so the values have to be in the process
    /// environment before the entry point runs. The environment name keeps
    /// <c>appsettings.Development.json</c> (and with it the seed and the database
    /// bootstrap) out of the test host.
    /// </summary>
    static ReviewServiceApiFactory()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "https://integration.test");
        Environment.SetEnvironmentVariable("Jwt__Audience", "https://integration.test");
        // A throwaway signing key: it exists only inside this test process.
        Environment.SetEnvironmentVariable(
            "Jwt__Key",
            "ZpBqKskmaXUJL2DJVkGLHbZpl7cNL9isbMbU89WAUZgjJEqDZbKMhY8smhE89mhW");
        Environment.SetEnvironmentVariable("Database__InitializeWhenEmpty", "false");
        Environment.SetEnvironmentVariable("SeedData__Enabled", "false");
        Environment.SetEnvironmentVariable("Frontend__BaseUrl", FrontendBaseUrl);
        // Smtp is mandatory at startup; the tests never reach a real server
        // because the recording queue replaces the dispatcher's input.
        Environment.SetEnvironmentVariable("Smtp__Host", "localhost");
        Environment.SetEnvironmentVariable("Smtp__FromAddress", "no-reply@integration.test");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ReviewServiceDbContext>>();
            services.RemoveAll<ReviewServiceDbContext>();

            services.AddDbContext<ReviewServiceDbContext>(options =>
                options.UseNpgsql(_postgresFixture.ConnectionString)
                    .AddInterceptors(RegistrationRaceInterceptor));

            // bcrypt at the production work factor (11) costs ~170 ms per call,
            // and these tests register and sign in on almost every case. They
            // assert the endpoints, not the hash cost, so the factor is lowered
            // here. Production still resolves PasswordService through the
            // parameterless constructor; the unit suite pins that default.
            services.RemoveAll<IPasswordService>();
            services.AddScoped<IPasswordService>(_ => new PasswordService(workFactor: 4));

            // The recording queue replaces the channel, so the background
            // dispatcher never runs and a test reads the mail synchronously.
            services.RemoveAll<IEmailQueue>();
            services.AddSingleton<RecordingEmailQueue>();
            services.AddSingleton<IEmailQueue>(
                serviceProvider => serviceProvider.GetRequiredService<RecordingEmailQueue>());
        });
    }

    /// <summary>
    /// Applies migrations, resets test data and seeds the administrator through
    /// the production repository, because no endpoint could create the first administrator.
    /// </summary>
    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<ReviewServiceDbContext>();
        await context.Database.MigrateAsync();
        await _postgresFixture.ResetDatabaseAsync();

        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var admin = await users.RegisterWithUsernameAsync(
            AdminUsername, AdminPassword, AdminEmail, CancellationToken.None);

        // The administrator is created through the production repository, so
        // nobody reads its activation mail here. Confirming it the way the
        // seeder does keeps the account able to sign in.
        admin.IsEmailConfirmed = true;
        await users.UpdateRoleAsync(admin.Id, UserRole.Admin, CancellationToken.None);
    }
}
