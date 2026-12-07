using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

public class DeleteProfileImageHandler
{
    private readonly TimeProvider _timeProvider;
    private readonly IUserRepository _userRepository;
    private readonly IProfileImageStorage _imageStorage;

    public DeleteProfileImageHandler(
        TimeProvider timeProvider,
        IUserRepository userRepository,
        IProfileImageStorage imageStorage)
    {
        _timeProvider = timeProvider;
        _userRepository = userRepository;
        _imageStorage = imageStorage;
    }

    public async Task<UserProfileViewModel> HandleAsync(long userId, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);
        var previousImageUrl = user.ImageUrl;

        user.ImageUrl = null;
        user.UpdatedAt = _timeProvider.GetUtcNow();

        await _userRepository.SaveChangesAsync(ct);
        await _imageStorage.DeleteAsync(previousImageUrl, ct);

        return user.ToProfileViewModel();
    }
}
