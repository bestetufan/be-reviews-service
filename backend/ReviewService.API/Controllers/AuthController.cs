using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReviewService.Application.Models;
using ReviewService.Application.Users;

namespace ReviewService.API.Controllers;

/// <summary>
/// Anonymous authentication endpoints. They live under /auth instead of /users
/// because they are reached from the signed-out forms, before any session
/// exists.
/// </summary>
[ApiController]
[Route("auth")]
public class AuthController(
    ForgotPasswordHandler forgotPassword,
    ResetPasswordHandler resetPassword,
    VerifyEmailHandler verifyEmail,
    ResendEmailVerificationHandler resendEmailVerification) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordModel model, CancellationToken ct)
    {
        await forgotPassword.HandleAsync(model.Email, ct);

        // The same answer for a known and an unknown address: the response must
        // not tell an attacker which e-mails have an account.
        return Ok(new { message = ForgotPasswordHandler.ResponseMessage });
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordModel model, CancellationToken ct)
    {
        await resetPassword.HandleAsync(model.Token, model.NewPassword, ct);

        // Deliberately no token pair: the user signs in again with the new
        // password, which also proves the reset worked.
        return NoContent();
    }

    // Verification and resending keep separate windows: spending every
    // activation attempt on a stale link must not also lock out the resend that
    // would replace it.
    [AllowAnonymous]
    [EnableRateLimiting("email-verification")]
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailModel model, CancellationToken ct)
    {
        await verifyEmail.HandleAsync(model.Token, ct);

        // No token pair either: the sign-in form is the next step, and it now
        // accepts the account.
        return NoContent();
    }

    [AllowAnonymous]
    [EnableRateLimiting("email-verification-resend")]
    [HttpPost("resend-verification")]
    public async Task<IActionResult> ResendVerification(
        ResendEmailVerificationModel model,
        CancellationToken ct)
    {
        await resendEmailVerification.HandleAsync(model.Email, ct);

        // The same answer for a known and an unknown address, and for an
        // address that is already confirmed.
        return Ok(new { message = ResendEmailVerificationHandler.ResponseMessage });
    }
}
