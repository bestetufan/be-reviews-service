namespace ReviewService.Application.Exceptions;

/// <summary>
/// The uploaded file is not a usable profile photo: empty, too large, or not a
/// JPEG/PNG/WebP image. The message is written for the client.
/// </summary>
public class InvalidProfileImageException : Exception
{
    public InvalidProfileImageException(string message) : base(message)
    {
    }
}
