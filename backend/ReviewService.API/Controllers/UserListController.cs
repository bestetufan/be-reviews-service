using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReviewService.API.Extensions;
using ReviewService.Application.Models;
using ReviewService.Application.UserLists;

namespace ReviewService.API.Controllers;

[Authorize]
[ApiController]
[Route("lists")]
public class UserListController(
    GetUserListsHandler getUserLists,
    CreateUserListHandler createUserList,
    UpdateUserListHandler updateUserList,
    DeleteUserListHandler deleteUserList,
    AddUserListItemHandler addUserListItem,
    RemoveUserListItemHandler removeUserListItem) : ControllerBase
{
    [HttpGet("", Name = "GetUserLists")]
    public async Task<ActionResult<IReadOnlyCollection<UserListViewModel>>> GetAll(CancellationToken ct)
    {
        return Ok(await getUserLists.HandleAsync(User.GetUserId(), ct));
    }

    [HttpPost("", Name = "CreateUserList")]
    public async Task<ActionResult<UserListViewModel>> Create(
        UserListCreateModel model,
        CancellationToken ct)
    {
        return Ok(await createUserList.HandleAsync(User.GetUserId(), model, ct));
    }

    [HttpPut("{id:long}", Name = "UpdateUserList")]
    public async Task<ActionResult> Update(
        long id,
        UserListUpdateModel model,
        CancellationToken ct)
    {
        await updateUserList.HandleAsync(id, User.GetUserId(), model, ct);

        return NoContent();
    }

    [HttpDelete("{id:long}", Name = "DeleteUserList")]
    public async Task<ActionResult> Delete(long id, CancellationToken ct)
    {
        await deleteUserList.HandleAsync(id, User.GetUserId(), ct);

        return NoContent();
    }

    [HttpPost("{id:long}/items", Name = "AddUserListItem")]
    public async Task<ActionResult> AddItem(
        long id,
        UserListAddItemModel model,
        CancellationToken ct)
    {
        await addUserListItem.HandleAsync(id, User.GetUserId(), model.ItemId, ct);

        return NoContent();
    }

    [HttpDelete("{id:long}/items/{itemId:long}", Name = "RemoveUserListItem")]
    public async Task<ActionResult> RemoveItem(
        long id,
        long itemId,
        CancellationToken ct)
    {
        await removeUserListItem.HandleAsync(id, User.GetUserId(), itemId, ct);

        return NoContent();
    }
}
