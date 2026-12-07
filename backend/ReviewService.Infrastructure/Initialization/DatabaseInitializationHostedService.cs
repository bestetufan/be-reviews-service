using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReviewService.Infrastructure.Seed;

namespace ReviewService.Infrastructure.Initialization;

/// <summary>
/// Bootstraps a development database that was wiped (for example by deleting the
/// Docker volume): an empty database gets its migrations and the seed data,
/// while a database that already has tables is left exactly as it is, so local
/// test data survives a restart.
/// </summary>
public class DatabaseInitializationHostedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DatabaseInitializationHostedService> _logger;

    public DatabaseInitializationHostedService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<DatabaseInitializationHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Database:InitializeWhenEmpty"))
        {
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        try
        {
            if (!await services.GetRequiredService<DatabaseInitializer>().InitializeIfEmptyAsync(cancellationToken))
            {
                return;
            }

            // Demo users and catalogue rows belong to local development only.
            // The configuration flag alone is not enough: a production
            // appsettings file could turn it on by accident.
            if (!_environment.IsDevelopment() ||
                !_configuration.GetValue<bool>("SeedData:Enabled"))
            {
                return;
            }

            await services.GetRequiredService<ReviewServiceSeeder>().SeedAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Initialisation is a development convenience. A missing database must
            // not stop the API from starting: Swagger and the rest of the app stay
            // usable, and the next start retries.
            _logger.LogError(
                exception,
                "The empty database could not be initialised. It may be unavailable.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
