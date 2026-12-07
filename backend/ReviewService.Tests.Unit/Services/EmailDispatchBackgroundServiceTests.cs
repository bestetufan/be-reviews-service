using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Services;
using ReviewService.Infrastructure.Email;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class EmailDispatchBackgroundServiceTests
{
    private const string Recipient = "recipient@example.test";
    private const string Subject = "Reset your password";
    private const string Password = "super-secret";

    [Fact]
    public async Task Send_ShouldLogMaskedRecipientSubjectAndServer()
    {
        var queue = new ChannelEmailQueue();
        var logger = new RecordingLogger<EmailDispatchBackgroundService>();
        using var service = new EmailDispatchBackgroundService(
            queue,
            new StubEmailSender(),
            Options.Create(Settings()),
            logger);

        await queue.EnqueueAsync(
            new EmailMessage(Recipient, Subject, "<p>body</p>"),
            CancellationToken.None);
        await service.StartAsync(CancellationToken.None);

        var entry = await logger.FirstEntry.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        entry.Level.Should().Be(LogLevel.Information);
        entry.Message.Should().Contain("r***@example.test");
        entry.Message.Should().Contain(Subject);
        entry.Message.Should().Contain("smtp.example.test:587");
        entry.Message.Should().NotContain(Recipient);
        entry.Message.Should().NotContain(Password);
    }

    [Fact]
    public async Task FailedSend_ShouldLogTheServerWithoutThePassword()
    {
        var failure = new InvalidOperationException("The server refused the connection.");
        var queue = new ChannelEmailQueue();
        var logger = new RecordingLogger<EmailDispatchBackgroundService>();
        using var service = new EmailDispatchBackgroundService(
            queue,
            new StubEmailSender(failure),
            Options.Create(Settings()),
            logger);

        await queue.EnqueueAsync(
            new EmailMessage(Recipient, Subject, "<p>body</p>"),
            CancellationToken.None);
        await service.StartAsync(CancellationToken.None);

        var entry = await logger.FirstEntry.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        entry.Level.Should().Be(LogLevel.Error);
        entry.Exception.Should().BeSameAs(failure);
        entry.Message.Should().Contain("could not be sent");
        entry.Message.Should().Contain("smtp.example.test:587");
        entry.Message.Should().NotContain(Password);
        entry.Message.Should().NotContain(Recipient);
    }

    private static SmtpSettings Settings() => new()
    {
        Host = "smtp.example.test",
        Port = 587,
        FromAddress = "no-reply@example.test",
        Username = "smtp-user",
        Password = Password
    };

    private sealed class StubEmailSender : IEmailSender
    {
        private readonly Exception? _failure;

        public StubEmailSender(Exception? failure = null) => _failure = failure;

        public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
        {
            if (_failure is not null)
            {
                throw _failure;
            }

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        private readonly TaskCompletionSource<LogEntry> _firstEntry =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<LogEntry> FirstEntry => _firstEntry.Task;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            _firstEntry.TrySetResult(new LogEntry(logLevel, exception, formatter(state, exception)));
    }

    private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);
}
