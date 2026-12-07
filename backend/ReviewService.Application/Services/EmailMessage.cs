namespace ReviewService.Application.Services;

/// <summary>
/// A rendered e-mail. The HTML body is composed by the use case, so the sender
/// only has to transport it. <paramref name="Flow"/> names the use case in logs.
/// </summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string Flow = EmailFlow.Unknown);
