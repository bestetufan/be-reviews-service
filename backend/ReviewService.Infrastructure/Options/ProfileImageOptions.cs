namespace ReviewService.Infrastructure.Options;

/// <summary>
/// Where uploaded profile photos live and the public base the API builds their
/// URLs from. The directory is mounted as a volume in compose so a restart does
/// not lose the files; the public base is the address a browser can reach, not
/// the internal service name.
/// </summary>
public class ProfileImageOptions
{
    public const string SectionName = "ProfileImages";

    public string Directory { get; set; } =
        Path.Combine(AppContext.BaseDirectory, "uploads", "profile");

    public string PublicBaseUrl { get; set; } = "http://localhost:5126";

    public string RequestPath { get; set; } = "/uploads/profile";
}
