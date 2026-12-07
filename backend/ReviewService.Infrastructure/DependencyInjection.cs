using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Images;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Infrastructure.Auth;
using ReviewService.Infrastructure.Email;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Initialization;
using ReviewService.Infrastructure.Options;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Infrastructure.Seed;
using ReviewService.Infrastructure.Services;
using ReviewService.Application.Options;

namespace ReviewService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IHostEnvironment environment)
    {
        services.AddDbContext<ReviewServiceDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
        });

        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IGenreRepository, GenreRepository>();
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPasswordResetRepository, PasswordResetRepository>();
        services.AddScoped<IEmailVerificationRepository, EmailVerificationRepository>();
        services.AddScoped<IWatchlistRepository, WatchlistRepository>();
        services.AddScoped<IUserListRepository, UserListRepository>();

        services.AddTransient<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddSingleton<IProfileImageStorage, ProfileImageStorage>();

        services.AddOptions<ProfileImageOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(ProfileImageOptions.SectionName).Bind(options));

        // Password reset mail is handed to a channel and delivered by a hosted
        // service, so the request never waits for SMTP.
        services.AddOptions<PasswordResetOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(PasswordResetOptions.SectionName).Bind(options));

        // Activation links and their own hourly budget, independent of the
        // password reset budget.
        services.AddOptions<EmailVerificationOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(EmailVerificationOptions.SectionName).Bind(options));

        services.AddOptions<FrontendOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(FrontendOptions.SectionName).Bind(options));

        // A host that cannot send mail must fail at startup, not when the first
        // reset request arrives. The validator names the missing setting.
        services.AddOptions<SmtpSettings>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(SmtpSettings.SectionName).Bind(options))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpSettings>>(
            new SmtpSettingsValidator(environment));

        services.AddSingleton<ChannelEmailQueue>();
        services.AddSingleton<IEmailQueue>(
            serviceProvider => serviceProvider.GetRequiredService<ChannelEmailQueue>());
        services.AddSingleton<MailKitEmailSender>();
        if (environment.IsDevelopment())
        {
            services.AddSingleton<ConsoleEmailSender>();
        }

        services.AddSingleton<IEmailSender>(serviceProvider =>
        {
            var smtp = serviceProvider.GetRequiredService<IOptions<SmtpSettings>>().Value;

            return environment.IsDevelopment() && !smtp.IsConfigured
                ? serviceProvider.GetRequiredService<ConsoleEmailSender>()
                : serviceProvider.GetRequiredService<MailKitEmailSender>();
        });
        services.AddHostedService<EmailDispatchBackgroundService>();

        // The forgot-password request only writes the address here; the worker
        // behind it does the lookup, the token and the mail, so a known address
        // takes as long as an unknown one.
        services.AddSingleton<ChannelPasswordResetRequestQueue>();
        services.AddSingleton<IPasswordResetRequestQueue>(
            serviceProvider => serviceProvider.GetRequiredService<ChannelPasswordResetRequestQueue>());
        services.AddHostedService<PasswordResetRequestWorker>();

        // Resending the activation link follows the same hand-off: the request
        // path only enqueues the address, the worker does the lookup and the mail.
        services.AddSingleton<ChannelEmailVerificationRequestQueue>();
        services.AddSingleton<IEmailVerificationRequestQueue>(
            serviceProvider => serviceProvider.GetRequiredService<ChannelEmailVerificationRequestQueue>());
        services.AddHostedService<EmailVerificationRequestWorker>();

        // The provider caches its answers for a few minutes; one process-wide
        // cache is enough and keeps an outbound search off a repeated keystroke.
        services.AddMemoryCache();

        // Credentials are optional on purpose: without them the host still
        // starts and only the image search answers "not configured".
        services.AddOptions<TmdbOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(TmdbOptions.SectionName).Bind(options));

        // Hardcover needs a read:catalog token. It is optional so the host
        // starts without it; only the book image search answers "not configured".
        services.AddOptions<HardcoverOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(HardcoverOptions.SectionName).Bind(options));

        // IGDB needs a Twitch app token. The pair is optional so the host starts
        // without it; only the game image search answers "not configured".
        services.AddOptions<IgdbOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                configuration.GetSection(IgdbOptions.SectionName).Bind(options));

        // The v3 key is a query parameter, so the default HttpClientFactory
        // request logs would expose it as part of the full request URL. AniList
        // has no key, but its request log is silenced too so every provider
        // behaves the same way and the search term stays out of the log.
        // Hardcover carries its token in a header and its search term in the
        // GraphQL body; its request log is silenced for the same reason.
        //
        // The typed client is named after the short type name
        // (TypeNameHelper.GetTypeDisplayName(..., fullName: false)), so the
        // filter has to use Name as well: a full name never matches and the
        // request logs stay on.
        services.AddLogging(logging => logging
            .AddFilter(
                $"System.Net.Http.HttpClient.{nameof(TmdbImageSearchProvider)}",
                LogLevel.None)
            .AddFilter(
                $"System.Net.Http.HttpClient.{nameof(AniListImageSearchProvider)}",
                LogLevel.None)
            .AddFilter(
                $"System.Net.Http.HttpClient.{nameof(HardcoverImageSearchProvider)}",
                LogLevel.None)
            .AddFilter(
                $"System.Net.Http.HttpClient.{nameof(IgdbImageSearchProvider)}",
                LogLevel.None)
            .AddFilter(
                $"System.Net.Http.HttpClient.{IgdbTokenService.HttpClientName}",
                LogLevel.None));

        // Each provider gets its own typed client. They must not share
        // IImageSearchProvider as the client type: the typed-client name is the
        // service type, so sharing it would also share one BaseAddress.
        services.AddHttpClient<TmdbImageSearchProvider>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<TmdbOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            // A slow catalogue must not hold the administrator's request open;
            // the provider turns the timeout into a 503 with a fixed sentence.
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddHttpClient<AniListImageSearchProvider>(client =>
        {
            client.BaseAddress = new Uri(AniListImageSearchProvider.BaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddHttpClient<HardcoverImageSearchProvider>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<HardcoverOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddHttpClient<IgdbImageSearchProvider>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<IgdbOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // The token request is a separate client: its URL may carry the client
        // id and secret in the documented query-string form, so its request log
        // is silenced under its own name as well.
        services.AddHttpClient(IgdbTokenService.HttpClientName, (serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<IgdbOptions>>().Value;
            client.BaseAddress = new Uri(options.TokenBaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // IGDB publishes four requests per second and eight open requests; the
        // gate keeps this process below both, shared by every user. Hardcover
        // publishes sixty requests per minute and a query depth of three; its
        // gate allows fifty starts per minute and four requests in flight.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IgdbRequestLimiter>();
        services.AddSingleton<IgdbTokenService>();
        services.AddSingleton<HardcoverRequestLimiter>();

        // The resolver needs every provider as one enumerable; the forwarders
        // keep that while the typed registrations stay per provider. Books
        // belongs to Hardcover.
        services.AddScoped<IImageSearchProvider>(
            serviceProvider => serviceProvider.GetRequiredService<TmdbImageSearchProvider>());
        services.AddScoped<IImageSearchProvider>(
            serviceProvider => serviceProvider.GetRequiredService<AniListImageSearchProvider>());
        services.AddScoped<IImageSearchProvider>(
            serviceProvider => serviceProvider.GetRequiredService<HardcoverImageSearchProvider>());
        services.AddScoped<IImageSearchProvider>(
            serviceProvider => serviceProvider.GetRequiredService<IgdbImageSearchProvider>());

        services.AddScoped<DatabaseInitializer>();
        services.AddScoped<ReviewServiceSeeder>();
        services.AddHostedService<DatabaseInitializationHostedService>();

        return services;
    }
}
