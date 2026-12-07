namespace ReviewService.Application.Models;

/// <summary>
/// What the verification endpoint learns once the token was consumed. The
/// address is not mailed again; the record only documents which account the
/// token confirmed.
/// </summary>
public sealed record EmailVerificationCompleted(string Email, string Username);
