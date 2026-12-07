namespace ReviewService.Application.Models;

/// <summary>
/// What the reset endpoint needs to send the "your password was changed"
/// notification after the transaction committed.
/// </summary>
public sealed record PasswordResetCompleted(string Email, string Username);
