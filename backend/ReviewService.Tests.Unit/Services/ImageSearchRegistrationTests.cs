using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application;
using ReviewService.Application.Images;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Images;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

/// <summary>
/// The image providers are registered in one place, and their HTTP request logs
/// must stay off: a TMDB key travels in the request URL, and the AniList and
/// Hardcover search terms travel in the request itself. A regression here
/// would be invisible in the provider tests, because those construct the
/// client by hand.
/// </summary>
public class ImageSearchRegistrationTests
{
    [Fact]
    public void AddInfrastructure_ShouldSilenceTheRequestLogsOfEveryImageProvider()
    {
        using var provider = BuildServiceProvider();

        var rules = provider.GetRequiredService<IOptions<LoggerFilterOptions>>().Value.Rules;

        foreach (var client in new[]
                 {
                     typeof(TmdbImageSearchProvider),
                     typeof(AniListImageSearchProvider),
                     typeof(HardcoverImageSearchProvider),
                     typeof(IgdbImageSearchProvider)
                 })
        {
            // The HttpClientFactory names a typed client after its short type
            // name; this is the exact category its request logging uses.
            var category = $"System.Net.Http.HttpClient.{client.Name}";

            rules.Should().Contain(
                rule => rule.CategoryName == category && rule.LogLevel == LogLevel.None,
                $"the request log of {client.Name} must not reach the log");
        }

        // The token request is a named client because its query-string form can
        // carry the client secret.
        rules.Should().Contain(
            rule => rule.CategoryName == $"System.Net.Http.HttpClient.{IgdbTokenService.HttpClientName}" &&
                    rule.LogLevel == LogLevel.None);
    }

    [Fact]
    public void AddInfrastructure_ShouldGiveEachProviderItsOwnNamedClient()
    {
        using var provider = BuildServiceProvider();
        var factory = provider.GetRequiredService<IHttpClientFactory>();

        // The factory names a typed client after its short type name. Asking for
        // that name must return the matching configuration; the providers must
        // not end up with one shared BaseAddress.
        var tmdb = factory.CreateClient(nameof(TmdbImageSearchProvider));
        var aniList = factory.CreateClient(nameof(AniListImageSearchProvider));
        var hardcover = factory.CreateClient(nameof(HardcoverImageSearchProvider));
        var igdb = factory.CreateClient(nameof(IgdbImageSearchProvider));
        var igdbToken = factory.CreateClient(IgdbTokenService.HttpClientName);

        tmdb.BaseAddress.Should().Be(new Uri("https://api.themoviedb.org/3/"));
        aniList.BaseAddress.Should().Be(new Uri(AniListImageSearchProvider.BaseUrl));
        hardcover.BaseAddress.Should().Be(new Uri(HardcoverImageSearchProvider.BaseUrl));
        igdb.BaseAddress.Should().Be(new Uri(IgdbImageSearchProvider.BaseUrl));
        igdbToken.BaseAddress.Should().Be(new Uri("https://id.twitch.tv/oauth2/"));
        tmdb.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        aniList.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        hardcover.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        igdb.Timeout.Should().Be(TimeSpan.FromSeconds(10));
        igdbToken.Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void AddInfrastructure_ShouldBindHardcoverTokenFromConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Hardcover:ApiToken"] = "test-hardcover-token"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(CreateProductionEnvironment());
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<HardcoverOptions>>().Value;

        options.ApiToken.Should().Be("test-hardcover-token");
        options.IsConfigured.Should().BeTrue();
    }

    [Fact]
    public void AddInfrastructure_ShouldBindIgdbCredentialsFromConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Igdb:ClientId"] = "test-client-id",
                ["Igdb:ClientSecret"] = "test-client-secret"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(CreateProductionEnvironment());
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<IgdbOptions>>().Value;

        options.ClientId.Should().Be("test-client-id");
        options.ClientSecret.Should().Be("test-client-secret");
        options.IsConfigured.Should().BeTrue();
    }

    [Fact]
    public void AddInfrastructure_ShouldResolveEveryProviderThroughTheResolver()
    {
        using var provider = BuildServiceProvider();

        var providers = provider.GetServices<IImageSearchProvider>().ToArray();

        providers.Should().HaveCount(4);
        providers.Should().ContainSingle(candidate => candidate is TmdbImageSearchProvider)
            .Which.SupportedCategories.Should().BeEquivalentTo("Movies", "Series");
        providers.Should().ContainSingle(candidate => candidate is AniListImageSearchProvider)
            .Which.SupportedCategories.Should().BeEquivalentTo("Anime");
        providers.Should().ContainSingle(candidate => candidate is HardcoverImageSearchProvider)
            .Which.SupportedCategories.Should().BeEquivalentTo("Books");
        providers.Should().ContainSingle(candidate => candidate is IgdbImageSearchProvider)
            .Which.SupportedCategories.Should().BeEquivalentTo("Games");

        var resolver = provider.GetRequiredService<ImageSearchProviderResolver>();

        resolver.Resolve("Anime").Should().BeOfType<AniListImageSearchProvider>();
        resolver.Resolve("movies").Should().BeOfType<TmdbImageSearchProvider>();
        resolver.Resolve("books").Should().BeOfType<HardcoverImageSearchProvider>();
        resolver.Resolve("games").Should().BeOfType<IgdbImageSearchProvider>();
        resolver.Resolve("POIs").Should().BeNull();
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddApplication();
        services.AddInfrastructure(CreateProductionEnvironment());

        return services.BuildServiceProvider();
    }

    private static IHostEnvironment CreateProductionEnvironment()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Production;
        return builder.Environment;
    }
}
