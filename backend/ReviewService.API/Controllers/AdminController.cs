using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.API.Extensions;
using ReviewService.Application.Users;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.API.Controllers;

/// <summary>
/// Maintenance of user accounts. Every action requires the administrator role;
/// the API refuses a change that would remove the caller's own role.
/// </summary>
[Authorize(Roles = UserRole.Admin)]
[ApiController]
[Route("admin/users")]
public class AdminController(
    GetUsersHandler getUsers,
    UpdateUserRoleHandler updateUserRole) : ControllerBase
{
    [HttpGet("", Name = "GetUsers")]
    public async Task<ActionResult<UserPageViewModel>> GetAll(
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = GetUsersHandler.DefaultPageSize,
        CancellationToken ct = default)
    {
        return Ok(await getUsers.HandleAsync(q, page, pageSize, ct));
    }

    [HttpPut("{id:long}/role", Name = "UpdateUserRole")]
    public async Task<ActionResult> UpdateRole(long id, UserRoleUpdateModel model, CancellationToken ct)
    {
        await updateUserRole.HandleAsync(id, User.GetUserId(), model, ct);

        return NoContent();
    }
}
