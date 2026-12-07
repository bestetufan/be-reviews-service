using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ReviewService.Application.Users;

namespace ReviewService.Infrastructure.Email;

/// <summary>
/// Runs the half of the resend request that must not happen on the request
/// path: the user lookup, the hourly budget, the token and the mail. One
/// failure belongs to one request — it is logged and the worker moves on, so a
/// single bad row or a database hiccup cannot stop every later resend.
/// </summary>
public sealed class EmailVerificationRequestWorker : BackgroundService
{
    private readonly ChannelEmailVerificationRequestQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailVerificationRequestWorker> _logger;

    public EmailVerificationRequestWorker(
        ChannelEmailVerificationRequestQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<EmailVerificationRequestWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var email in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    // The scoped services (repositories, handler) live exactly as
                    // long as one request.
                    using var scope = _scopeFactory.CreateScope();

                    var handler = scope.ServiceProvider
                        .GetRequiredService<ResendEmailVerificationHandler>();

                    await handler.ProcessAsync(email, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    // Only the type of the failure: the message can carry SQL or
                    // a path, and the request carries an address and a token.
                    _logger.LogError(
                        "An email confirmation request could not be processed ({ExceptionType}).",
                        exception.GetType().Name);
                }
                finally
                {
                    _queue.MarkProcessed();
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown: the requests still in the channel go with the process.
        }
    }
}
