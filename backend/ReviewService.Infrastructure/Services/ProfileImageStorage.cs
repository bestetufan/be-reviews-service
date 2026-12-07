using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewService.Application.Services;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Infrastructure.Services;

public class ProfileImageStorage : IProfileImageStorage
{
    private readonly ProfileImageOptions _options;
    private readonly ILogger<ProfileImageStorage> _logger;

    public ProfileImageStorage(
        IOptions<ProfileImageOptions> options,
        ILogger<ProfileImageStorage> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct)
    {
        Directory.CreateDirectory(_options.Directory);

        // The client never supplies the file name, so it cannot escape the
        // upload directory or overwrite another user's image.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(_options.Directory, fileName);

        await using (var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81_920,
            useAsync: true))
        {
            await content.CopyToAsync(file, ct);
        }

        return BuildPublicUrl(fileName);
    }

    public Task DeleteAsync(string? imageUrl, CancellationToken ct)
    {
        try
        {
            var path = GetLocalImagePath(imageUrl);
            if (path is not null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception)
        {
            _logger.LogWarning("Could not delete a stored profile photo.");
        }

        return Task.CompletedTask;
    }

    private string? GetLocalImagePath(string? imageUrl)
    {
        var prefix = BuildPublicUrl(string.Empty);
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !imageUrl.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var pathComponent = imageUrl[prefix.Length..];
        if (pathComponent.Contains('/') || pathComponent.Contains('\\'))
        {
            return null;
        }

        var fileName = Path.GetFileName(pathComponent);
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName is "." or ".." ||
            fileName.Contains("..", StringComparison.Ordinal) ||
            !string.Equals(fileName, pathComponent, StringComparison.Ordinal))
        {
            return null;
        }

        var directory = Path.GetFullPath(_options.Directory);
        var fullPath = Path.GetFullPath(Path.Combine(directory, fileName));
        var relativePath = Path.GetRelativePath(directory, fullPath);
        if (relativePath is "." or ".." ||
            relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
            relativePath.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal) ||
            Path.IsPathRooted(relativePath))
        {
            return null;
        }

        return fullPath;
    }

    private string BuildPublicUrl(string fileName) =>
        $"{_options.PublicBaseUrl.TrimEnd('/')}{NormalizedRequestPath}/{fileName}";

    private string NormalizedRequestPath =>
        $"/{_options.RequestPath.Trim('/')}";
}
