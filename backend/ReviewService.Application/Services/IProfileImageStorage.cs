namespace ReviewService.Application.Services;

/// <summary>
/// Stores profile photos outside the database and hands back the public URL to
/// persist on the user. The implementation owns the file system details; the
/// use case only decides which image is allowed in.
/// </summary>
public interface IProfileImageStorage
{
    /// <returns>The absolute public URL of the stored image.</returns>
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct);

    /// <summary>
    /// Removes a previously stored image. URLs that do not point at this
    /// storage are ignored, so an external avatar is never touched.
    /// </summary>
    Task DeleteAsync(string? imageUrl, CancellationToken ct);
}
