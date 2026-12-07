using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Options;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class ResetPasswordHandlerTests
{
    private static readonly DateTimeOffset UtcNow = TestData.Timestamp;
    private static readonly DateTime Now = TestData.Timestamp.UtcDateTime;

    private readonly Mock<IPasswordResetRepository> _resetRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IPasswordService> _passwordServiceMock = new(MockBehavior.Strict);
    private readonly Mock<IEmailQueue> _emailQueueMock = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _timeProviderMock = new();

    private readonly ResetPasswordHandler _sut;

    public ResetPasswordHandlerTests()
    {
        _timeProviderMock.Setup(q => q.GetUtcNow()).Returns(UtcNow);

        _sut = new ResetPasswordHandler(
            _resetRepositoryMock.Object,
            _passwordServiceMock.Object,
            _emailQueueMock.Object,
            _timeProviderMock.Object,
            Options.Create(new FrontendOptions { BaseUrl = "http://localhost:3000" }));
    }

    [Fact]
    public async Task HandleAsync_WithAValidToken_ShouldStoreTheNewPasswordAndNotifyTheUser()
    {
        _passwordServiceMock
            .Setup(s => s.Hash("NewSecret123"))
            .Returns("new bcrypt hash");

        string? storedStamp = null;
        _resetRepositoryMock
            .Setup(r => r.ResetPasswordAsync(
                It.IsAny<string>(),
                "new bcrypt hash",
                It.IsAny<string>(),
                Now,
                CancellationToken.None))
            .Callback<string, string, string, DateTime, CancellationToken>(
                (_, _, stamp, _, _) => storedStamp = stamp)
            .ReturnsAsync(new PasswordResetCompleted("alice@mail.com", "alice"));

        EmailMessage? sent = null;
        _emailQueueMock
            .Setup(q => q.EnqueueAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent = message)
            .Returns(ValueTask.CompletedTask);

        await _sut.HandleAsync("token", "NewSecret123", CancellationToken.None);

        storedStamp.Should().MatchRegex("^[0-9a-f]{32}$");
        sent.Should().NotBeNull();
        sent!.To.Should().Be("alice@mail.com");
        sent.Subject.Should().Be("Your password was changed");
        sent.HtmlBody.Should().Contain("http://localhost:3000/login");
    }

    [Fact]
    public async Task HandleAsync_ShouldHashTheTrimmedToken()
    {
        const string token = "  a-valid-token  ";
        var expectedHash = PasswordResetTokenGenerator.Hash("a-valid-token");

        _passwordServiceMock
            .Setup(s => s.Hash("NewSecret123"))
            .Returns("new bcrypt hash");
        _resetRepositoryMock
            .Setup(r => r.ResetPasswordAsync(
                expectedHash,
                "new bcrypt hash",
                It.IsAny<string>(),
                Now,
                CancellationToken.None))
            .ReturnsAsync(new PasswordResetCompleted("alice@mail.com", "alice"));
        _emailQueueMock
            .Setup(q => q.EnqueueAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Returns(ValueTask.CompletedTask);

        await _sut.HandleAsync(token, "NewSecret123", CancellationToken.None);
    }

    [Fact]
    public async Task HandleAsync_WithAnInvalidToken_ShouldThrowWithoutSendingMail()
    {
        _passwordServiceMock
            .Setup(s => s.Hash("NewSecret123"))
            .Returns("new bcrypt hash");
        _resetRepositoryMock
            .Setup(r => r.ResetPasswordAsync(
                It.IsAny<string>(),
                "new bcrypt hash",
                It.IsAny<string>(),
                Now,
                CancellationToken.None))
            .ReturnsAsync((PasswordResetCompleted?)null);

        var action = () => _sut.HandleAsync("expired-token", "NewSecret123", CancellationToken.None);

        await action.Should().ThrowAsync<InvalidPasswordResetTokenException>()
            .WithMessage(InvalidPasswordResetTokenException.DefaultMessage);
        _emailQueueMock.Verify(
            q => q.EnqueueAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
