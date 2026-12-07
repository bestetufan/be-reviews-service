using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Models;

namespace ReviewService.API.Services;

/// <summary>
/// Grants the administrator role to the usernames listed under
/// <c>Admin:Usernames</c>. The first administrator cannot be created through the
/// API, because every endpoint that changes a role already requires one, so the
/// list in configuration is the way in. The promotion runs on every start and is
/// idempotent: a configured username that was demoted in the admin screen gets
/// the role back, which is the point of it being the source of the first
/// administrator.
/// </summary>
public class AdminBootstrapHostedService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminBootstrapHostedService> _logger;

    public AdminBootstrapHostedService(
        IServiceProvider serviceProvider,
        IConfiguration configuration,
        ILogger<AdminBootstrapHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var usernames = _configuration.GetSection("Admin:Usernames").Get<string[]>() ?? [];

        if (usernames.Length == 0)
        {
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        try
        {
            foreach (var username in usernames)
            {
                var user = await userRepository.FindByUsernameAsync(username, cancellationToken);

                if (user is null)
                {
                    _logger.LogWarning(
                        "The configured administrator '{Username}' does not exist yet. Register that account and restart the API to promote it.",
                        username);
                    continue;
                }

                if (user.Role == UserRole.Admin)
                {
                    continue;
                }

                await userRepository.UpdateRoleAsync(user.Id, UserRole.Admin, cancellationToken);

                _logger.LogInformation("'{Username}' was promoted to administrator.", username);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // The promotion is a development convenience. A database without the
            // role column, or one that is down, must not stop the API: the admin
            // screen answers with an error until the schema is updated.
            _logger.LogError(
                exception,
                "The configured administrators could not be promoted. Has the schema been updated (dotnet ef database update)?");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
