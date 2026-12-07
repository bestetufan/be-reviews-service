using FluentAssertions;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class UpdateProfileImageHandlerTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
    private static readonly byte[] Webp =
    [
        0x52, 0x49, 0x46, 0x46, 0x1A, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50
    ];

    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IProfileImageStorage> _storageMock = new(MockBehavior.Strict);

    private UpdateProfileImageHandler CreateHandler() =>
        new(TimeProvider.System, _repositoryMock.Object, _storageMock.Object);

    [Theory]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/png", ".png")]
    [InlineData("image/webp", ".webp")]
    public async Task HandleAsync_WithSupportedImage_ShouldStoreUrlAndReturnProfile(
        string contentType,
        string expectedExtension)
    {
        var bytes = contentType switch
        {
            "image/png" => Png,
            "image/webp" => Webp,
            _ => Jpeg
        };
        var user = new UserBuilder()
            .WithId(1)
            .WithImageUrl("https://example.com/old.jpg")
            .Build();
        const string storedUrl = "http://localhost:5126/uploads/profile/new.jpg";

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(user);
        _storageMock
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), expectedExtension, CancellationToken.None))
            .ReturnsAsync(storedUrl);
        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);
        _storageMock
            .Setup(s => s.DeleteAsync("https://example.com/old.jpg", CancellationToken.None))
            .Returns(Task.CompletedTask);

        var result = await CreateHandler().HandleAsync(
            1,
            new MemoryStream(bytes),
            contentType,
            CancellationToken.None);

        result.ImageUrl.Should().Be(storedUrl);
        user.ImageUrl.Should().Be(storedUrl);
        user.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task HandleAsync_WithUnsupportedContentType_ShouldRejectBeforeSaving()
    {
        var action = () => CreateHandler().HandleAsync(
            1,
            new MemoryStream(Jpeg),
            "image/gif",
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidProfileImageException>();
    }

    [Fact]
    public async Task HandleAsync_WithBytesThatDoNotMatchAnImage_ShouldReject()
    {
        var action = () => CreateHandler().HandleAsync(
            1,
            new MemoryStream("not an image"u8.ToArray()),
            "image/png",
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidProfileImageException>();
    }

    [Fact]
    public async Task HandleAsync_WithEmptyFile_ShouldReject()
    {
        var action = () => CreateHandler().HandleAsync(
            1,
            new MemoryStream(),
            "image/jpeg",
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidProfileImageException>();
    }

    [Fact]
    public async Task HandleAsync_WithFileOverTwoMegabytes_ShouldRejectBeforeSaving()
    {
        var oversized = new byte[(2 * 1024 * 1024) + 1];
        Jpeg.CopyTo(oversized, 0);

        var action = () => CreateHandler().HandleAsync(
            1,
            new MemoryStream(oversized),
            "image/jpeg",
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidProfileImageException>();
    }

    [Fact]
    public async Task HandleAsync_WhenSavingTheUserFails_ShouldRemoveTheNewFile()
    {
        var user = new UserBuilder().WithId(1).Build();
        const string storedUrl = "http://localhost:5126/uploads/profile/new.jpg";

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(user);
        _storageMock
            .Setup(s => s.SaveAsync(It.IsAny<Stream>(), ".jpg", CancellationToken.None))
            .ReturnsAsync(storedUrl);
        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("database is down"));
        _storageMock
            .Setup(s => s.DeleteAsync(storedUrl, CancellationToken.None))
            .Returns(Task.CompletedTask);

        var action = () => CreateHandler().HandleAsync(
            1,
            new MemoryStream(Jpeg),
            "image/jpeg",
            CancellationToken.None);

        await action.Should().ThrowAsync<InvalidOperationException>();
        user.ImageUrl.Should().BeNull();
    }
}
