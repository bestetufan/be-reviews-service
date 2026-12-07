using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ReviewService.Application.Models;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

/// <summary>
/// The request path only hands the normalized address to the queue; everything
/// that touches the database or a mailbox runs in <c>ProcessAsync</c>, behind the
/// worker. The strict mocks are the proof: a call the test did not expect fails
/// it.
/// </summary>
public class ForgotPasswordHandlerTests
{
    private static readonly DateTimeOffset Now = TestData.Timestamp;

    private readonly Mock<IPasswordResetRequestQueue> _requestQueueMock = new(MockBehavior.Strict);
    private readonly Mock<IUserRepository> _userRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IPasswordResetRepository> _resetRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IEmailQueue> _emailQueueMock = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<ILogger<ForgotPasswordHandler>> _loggerMock = new();

    private readonly ForgotPasswordHandler _sut;

    public ForgotPasswordHandlerTests()
    {
        _timeProviderMock.Setup(q => q.GetUtcNow()).Returns(Now);

        _sut = new ForgotPasswordHandler(
            _requestQueueMock.Object,
            _userRepositoryMock.Object,
            _resetRepositoryMock.Object,
            _emailQueueMock.Object,
            _timeProviderMock.Object,
            Options.Create(new PasswordResetOptions
            {
                TokenLifetimeMinutes = 30,
                EmailHourlyLimit = 3
            }),
            Options.Create(new FrontendOptions { BaseUrl = "http://localhost:3000/" }),
            _loggerMock.Object);
    }

    [Fact]
    public async Task HandleAsync_ShouldOnlyQueueTheNormalizedAddress()
    {
        _requestQueueMock
            .Setup(q => q.EnqueueAsync("alice@mail.com", CancellationToken.None))
            .Returns(ValueTask.CompletedTask);

        // "Alice@Mail.com " and the address of an account must take the same
        // path, so the handler may not look anything up.
        await _sut.HandleAsync(" Alice@Mail.com ", CancellationToken.None);

        _requestQueueMock.Verify(
            q => q.EnqueueAsync("alice@mail.com", CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_WithUnknownEmail_ShouldDoTheSameWorkAndSendNothing()
    {
        _resetRepositoryMock
            .Setup(r => r.CountIssuedSinceAsync("nobody@mail.com", Now.AddHours(-1), CancellationToken.None))
            .ReturnsAsync(0);
        _userRepositoryMock
            .Setup(r => r.FindByEmailAsync("nobody@mail.com", CancellationToken.None))
            .ReturnsAsync((ReviewService.Domain.Entities.User?)null);

        await _sut.ProcessAsync("nobody@mail.com", CancellationToken.None);

        _resetRepositoryMock.Verify(
            r => r.CreateAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _emailQueueMock.Verify(
            q => q.EnqueueAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_WithKnownEmail_ShouldStoreOnlyTheHashAndSendTheLink()
    {
        var user = new UserBuilder()
            .WithId(5)
            .WithUsername("alice")
            .WithEmail("alice@mail.com")
            .Build();

        _resetRepositoryMock
            .Setup(r => r.CountIssuedSinceAsync("alice@mail.com", Now.AddHours(-1), CancellationToken.None))
            .ReturnsAsync(0);
        _userRepositoryMock
            .Setup(r => r.FindByEmailAsync("alice@mail.com", CancellationToken.None))
            .ReturnsAsync(user);

        string? storedHash = null;
        _resetRepositoryMock
            .Setup(r => r.CreateAsync(
                5,
                It.IsAny<string>(),
                Now,
                Now.UtcDateTime.AddMinutes(30),
                CancellationToken.None))
            .Callback<long, string, DateTimeOffset, DateTime, CancellationToken>(
                (_, hash, _, _, _) => storedHash = hash)
            .Returns(Task.CompletedTask);

        EmailMessage? sent = null;
        _emailQueueMock
            .Setup(q => q.EnqueueAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent = message)
            .Returns(ValueTask.CompletedTask);

        await _sut.ProcessAsync("alice@mail.com", CancellationToken.None);

        storedHash.Should().MatchRegex("^[0-9a-f]{64}$");
        sent.Should().NotBeNull();
        sent!.To.Should().Be("alice@mail.com");
        sent.Subject.Should().Be("Reset your password");
        sent.HtmlBody.Should().Contain("http://localhost:3000/reset-password?token=");
        sent.HtmlBody.Should().NotContain(storedHash!);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheHourlyLimitIsReached_ShouldSendNothingWithoutFailing()
    {
        _resetRepositoryMock
            .Setup(r => r.CountIssuedSinceAsync("alice@mail.com", Now.AddHours(-1), CancellationToken.None))
            .ReturnsAsync(3);

        await _sut.ProcessAsync("alice@mail.com", CancellationToken.None);

        _userRepositoryMock.Verify(
            r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _resetRepositoryMock.Verify(
            r => r.CreateAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _emailQueueMock.Verify(
            q => q.EnqueueAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheHourlyLimitIsReached_ShouldLogTheBudgetWithoutTheAddress()
    {
        _resetRepositoryMock
            .Setup(r => r.CountIssuedSinceAsync("alice@mail.com", Now.AddHours(-1), CancellationToken.None))
            .ReturnsAsync(3);

        await _sut.ProcessAsync("alice@mail.com", CancellationToken.None);

        var log = _loggerMock.Invocations
            .Should()
            .ContainSingle(invocation => invocation.Method.Name == nameof(ILogger.Log))
            .Which;

        ((LogLevel)log.Arguments[0]!).Should().Be(LogLevel.Information);

        var message = log.Arguments[2].ToString()!;
        message.Should().Contain("PasswordReset");
        message.Should().Contain("Limit=3");
        message.Should().Contain("Recipient=");
        message.Should().NotContain("alice@mail.com");
    }

    [Fact]
    public async Task ProcessAsync_ShouldHtmlEncodeTheUsername()
    {
        var user = new UserBuilder()
            .WithId(5)
            .WithUsername("<script>alert(1)</script>")
            .WithEmail("alice@mail.com")
            .Build();

        _resetRepositoryMock
            .Setup(r => r.CountIssuedSinceAsync("alice@mail.com", Now.AddHours(-1), CancellationToken.None))
            .ReturnsAsync(0);
        _userRepositoryMock
            .Setup(r => r.FindByEmailAsync("alice@mail.com", CancellationToken.None))
            .ReturnsAsync(user);
        _resetRepositoryMock
            .Setup(r => r.CreateAsync(
                It.IsAny<long>(),
                It.IsAny<string>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        EmailMessage? sent = null;
        _emailQueueMock
            .Setup(q => q.EnqueueAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent = message)
            .Returns(ValueTask.CompletedTask);

        await _sut.ProcessAsync("alice@mail.com", CancellationToken.None);

        sent!.HtmlBody.Should().Contain("&lt;script&gt;");
        sent.HtmlBody.Should().NotContain("<script>");
    }
}
