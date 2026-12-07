using FluentAssertions;
using Moq;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Application.Users;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class DeleteProfileImageHandlerTests
{
    [Fact]
    public async Task HandleAsync_ClearsPhotoAndDeletesStoredImage()
    {
        const string imageUrl = "http://localhost:5126/uploads/profile/photo.png";
        var user = new UserBuilder().WithId(1).WithImageUrl(imageUrl).Build();
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var imageStorage = new Mock<IProfileImageStorage>(MockBehavior.Strict);

        repository
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(user);
        repository
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);
        imageStorage
            .Setup(s => s.DeleteAsync(imageUrl, CancellationToken.None))
            .Returns(Task.CompletedTask);

        var result = await new DeleteProfileImageHandler(
                TimeProvider.System,
                repository.Object,
                imageStorage.Object)
            .HandleAsync(1, CancellationToken.None);

        result.ImageUrl.Should().BeNull();
        user.ImageUrl.Should().BeNull();
        user.UpdatedAt.Should().NotBeNull();
    }
}
