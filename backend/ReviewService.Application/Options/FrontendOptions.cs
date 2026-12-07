namespace ReviewService.Application.Options;

/// <summary>
/// The public address of the Next.js application. Password reset links point at
/// it, so it has to be reachable from the browser, not from the API container.
/// </summary>
public class FrontendOptions
{
    public const string SectionName = "Frontend";

    public string BaseUrl { get; set; } = string.Empty;
}
