using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReviewService.API.Extensions;
using ReviewService.Application.Reviews;
using ReviewService.Application.UserLists;
using ReviewService.Application.Users;
using ReviewService.Application.Watchlists;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("users")]
public class UserController(
    LoginHandler login,
    RefreshTokenHandler refreshToken,
    RegisterHandler register,
    GetCurrentUserHandler getCurrentUser,
    GetPublicUserProfileHandler getPublicUserProfile,
    SearchUsersHandler searchUsers,
    UpdateUsernameHandler updateUsername,
    UpdateProfileImageHandler updateProfileImage,
    DeleteProfileImageHandler deleteProfileImage,
    DeleteAccountHandler deleteAccount,
    GetUserReviewsHandler getUserReviews,
    GetUserWatchlistHandler getUserWatchlist,
    GetUserListsHandler getUserLists) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken ct)
    {
        AuthTokens tokens = await login.HandleAsync(model, ct);

        return Ok(new
        {
            access_token = tokens.AccessToken,
            refresh_token = tokens.RefreshToken
        });
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshTokenViewModel model, CancellationToken ct)
    {
        AuthTokens tokens = await refreshToken.HandleAsync(model.RefreshToken, ct);

        return Ok(new
        {
            access_token = tokens.AccessToken,
            refresh_token = tokens.RefreshToken
        });
    }

    [AllowAnonymous]
    [EnableRateLimiting("user-registration")]
    [HttpPost("register")]
    public async Task<ActionResult> Register(RegisterViewModel model, CancellationToken ct)
    {
        await register.HandleAsync(model, ct);

        return NoContent();
    }

    [HttpGet("me", Name = "GetCurrentUser")]
    public async Task<ActionResult<UserProfileViewModel>> GetMe(CancellationToken ct)
    {
        return Ok(await getCurrentUser.HandleAsync(User.GetUserId(), ct));
    }

    [HttpPatch("me/username", Name = "UpdateUsername")]
    public async Task<ActionResult<UserProfileViewModel>> UpdateMyUsername(
        UpdateUsernameModel model,
        CancellationToken ct)
    {
        return Ok(await updateUsername.HandleAsync(User.GetUserId(), model, ct));
    }

    [HttpPost("me/image", Name = "UpdateProfileImage")]
    [RequestSizeLimit(2_500_000)]
    public async Task<ActionResult<UserProfileViewModel>> UpdateMyImage(
        IFormFile file,
        CancellationToken ct)
    {
        await using var content = file.OpenReadStream();

        return Ok(await updateProfileImage.HandleAsync(
            User.GetUserId(),
            content,
            file.ContentType,
            ct));
    }

    [HttpDelete("me/image", Name = "DeleteProfileImage")]
    public async Task<ActionResult<UserProfileViewModel>> DeleteMyImage(CancellationToken ct)
    {
        return Ok(await deleteProfileImage.HandleAsync(User.GetUserId(), ct));
    }

    [AllowAnonymous]
    [HttpGet("search", Name = "SearchUsers")]
    public async Task<ActionResult<IReadOnlyCollection<PublicUserProfileViewModel>>> Search(
        [FromQuery] string? search,
        [FromQuery] int limit,
        CancellationToken ct)
    {
        return Ok(await searchUsers.HandleAsync(search, limit, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}", Name = "GetPublicUserProfile")]
    public async Task<ActionResult<PublicUserProfileViewModel>> GetById(long id, CancellationToken ct)
    {
        return Ok(await getPublicUserProfile.HandleAsync(id, ct));
    }

    // An administrator removes another account. The route stays under /users so
    // it matches the client's user resource; the self-deletion rule lives in the
    // handler because a direct caller must obey it too.
    [Authorize(Roles = UserRole.Admin)]
    [HttpDelete("{id:long}", Name = "DeleteUser")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteAccount.HandleByAdminAsync(User.GetUserId(), id, ct);

        return NoContent();
    }

    [HttpDelete("me", Name = "DeleteCurrentUser")]
    public async Task<ActionResult> DeleteMe(DeleteAccountModel model, CancellationToken ct)
    {
        await deleteAccount.HandleSelfAsync(User.GetUserId(), model.Password, ct);

        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("by-username/{username}", Name = "GetPublicUserProfileByUsername")]
    public async Task<ActionResult<PublicUserProfileViewModel>> GetByUsername(
        string username,
        CancellationToken ct)
    {
        return Ok(await getPublicUserProfile.HandleByUsernameAsync(username, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}/lists", Name = "GetListsByUserId")]
    public async Task<ActionResult<IReadOnlyCollection<UserListViewModel>>> GetListsByUserId(
        long id,
        CancellationToken ct)
    {
        return Ok(await getUserLists.HandleAsync(id, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}/reviews", Name = "GetPublicReviewsByUserId")]
    public async Task<ActionResult<IReadOnlyCollection<ReviewViewModel>>> GetReviewsByUserId(
        long id,
        CancellationToken ct)
    {
        return Ok(await getUserReviews.HandleAsync(id, ct));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}/watchlists", Name = "GetPublicWatchlistByUserId")]
    public async Task<ActionResult<IReadOnlyCollection<WatchlistViewModel>>> GetWatchlistByUserId(
        long id,
        CancellationToken ct)
    {
        return Ok(await getUserWatchlist.HandleAsync(id, ct));
    }

    [HttpGet("/reviews", Name = "GetReviewsByUserId")]
    public async Task<ActionResult<IReadOnlyCollection<ReviewViewModel>>> GetReviews(CancellationToken ct)
    {
        return Ok(await getUserReviews.HandleAsync(User.GetUserId(), ct));
    }

    [HttpGet("/watchlists", Name = "GetWatchlistByUserId")]
    public async Task<ActionResult<IReadOnlyCollection<WatchlistViewModel>>> GetWatchlist(CancellationToken ct)
    {
        return Ok(await getUserWatchlist.HandleAsync(User.GetUserId(), ct));
    }
}
