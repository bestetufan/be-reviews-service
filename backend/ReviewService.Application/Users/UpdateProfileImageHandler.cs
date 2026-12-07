using ReviewService.Application.Exceptions;
using ReviewService.Application.Mapping;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

/// <summary>
/// Replaces the caller's profile photo with an uploaded file. Validation lives
/// here so the controller stays a transport adapter: the size limit and the
/// JPEG/PNG/WebP signatures are checked before anything touches the disk, and
/// the previous image is removed only after the new URL is persisted.
/// </summary>
public class UpdateProfileImageHandler
{
    private const long MaxBytes = 2 * 1024 * 1024;

    private const string EmptyMessage = "Choose an image to upload.";
    private const string TooLargeMessage = "Profile photos must be 2 MB or smaller.";
    private const string UnsupportedMessage =
        "Profile photos must be a JPEG, PNG or WebP image.";

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private readonly TimeProvider _timeProvider;
    private readonly IUserRepository _userRepository;
    private readonly IProfileImageStorage _imageStorage;

    public UpdateProfileImageHandler(
        TimeProvider timeProvider,
        IUserRepository userRepository,
        IProfileImageStorage imageStorage)
    {
        _timeProvider = timeProvider;
        _userRepository = userRepository;
        _imageStorage = imageStorage;
    }

    public async Task<UserProfileViewModel> HandleAsync(
        long userId,
        Stream content,
        string contentType,
        CancellationToken ct)
    {
        var normalizedContentType = contentType
            .Split(';', 2, StringSplitOptions.TrimEntries)[0]
            .ToLowerInvariant();

        if (!AllowedContentTypes.Contains(normalizedContentType))
        {
            throw new InvalidProfileImageException(UnsupportedMessage);
        }

        var bytes = await ReadWithinLimitAsync(content, ct);
        if (bytes.Length == 0)
        {
            throw new InvalidProfileImageException(EmptyMessage);
        }

        // The declared content type is a hint from the client; the bytes decide
        // which extension the stored file gets.
        var extension = DetectExtension(bytes)
            ?? throw new InvalidProfileImageException(UnsupportedMessage);

        var user = await _userRepository.GetByIdAsync(userId, ct);
        var previousImageUrl = user.ImageUrl;

        using var image = new MemoryStream(bytes, writable: false);
        var imageUrl = await _imageStorage.SaveAsync(image, extension, ct);

        try
        {
            user.ImageUrl = imageUrl;
            user.UpdatedAt = _timeProvider.GetUtcNow();

            await _userRepository.SaveChangesAsync(ct);
        }
        catch
        {
            // The row was not updated, so the freshly written file must not stay
            // behind as an orphan and the tracked entity goes back to its old
            // value.
            user.ImageUrl = previousImageUrl;
            await _imageStorage.DeleteAsync(imageUrl, ct);
            throw;
        }

        await _imageStorage.DeleteAsync(previousImageUrl, ct);

        return user.ToProfileViewModel();
    }

    private static async Task<byte[]> ReadWithinLimitAsync(Stream content, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81_920];

        long total = 0;
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            total += read;
            if (total > MaxBytes)
            {
                throw new InvalidProfileImageException(TooLargeMessage);
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static string? DetectExtension(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF &&
            bytes[1] == 0xD8 &&
            bytes[2] == 0xFF)
        {
            return ".jpg";
        }

        ReadOnlySpan<byte> png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (bytes.Length >= png.Length && bytes[..png.Length].SequenceEqual(png))
        {
            return ".png";
        }

        if (bytes.Length >= 12 &&
            bytes[..4].SequenceEqual("RIFF"u8) &&
            bytes.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
