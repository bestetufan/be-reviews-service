namespace ReviewService.Application.Services;

/// <summary>
/// Hands a "send me the activation link again" request to the background
/// worker. The request path only writes the normalized address here, so a known
/// and an unknown address do the same work and answer in the same time;
/// looking the user up, spending the hourly budget, creating the token and
/// queueing the mail all happen behind the scene. A full queue drops the
/// request instead of blocking the caller.
/// </summary>
public interface IEmailVerificationRequestQueue
{
    ValueTask EnqueueAsync(string normalizedEmail, CancellationToken ct);
}
