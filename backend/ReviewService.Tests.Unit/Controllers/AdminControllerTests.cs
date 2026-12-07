using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ReviewService.API.Controllers;
using ReviewService.Application.Users;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Models;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Controllers;

public class AdminControllerTests
{
    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly AdminController _sut;

    public AdminControllerTests()
    {
        // The controller is wired to the real use cases; only the repository is a fake.
        _sut = new AdminController(
            new GetUsersHandler(_repositoryMock.Object),
            new UpdateUserRoleHandler(_repositoryMock.Object))
        {
            ControllerContext =
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "1")
                    }, "mock auth"))
                }
            }
        };
    }

    [Fact]
    public async Task UpdateRole_WithValidRequest_ShouldReturnNoContent()
    {
        _repositoryMock
            .Setup(r => r.UpdateRoleAsync(2, UserRole.Admin, CancellationToken.None))
            .Returns(Task.CompletedTask);

        var result = await _sut.UpdateRole(2, new UserRoleUpdateModel { Role = UserRole.Admin }, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status204NoContent);
    }

    [Fact]
    public async Task UpdateRole_WithAnUnknownRole_ShouldThrowRoleChangeNotAllowedException()
    {
        Func<Task> action = () => _sut.UpdateRole(2, new UserRoleUpdateModel { Role = "Owner" }, CancellationToken.None);

        await action.Should().ThrowAsync<RoleChangeNotAllowedException>();
    }

    [Fact]
    public async Task UpdateRole_RemovingYourOwnRole_ShouldThrowRoleChangeNotAllowedException()
    {
        Func<Task> action = () => _sut.UpdateRole(1, new UserRoleUpdateModel { Role = UserRole.User }, CancellationToken.None);

        await action.Should().ThrowAsync<RoleChangeNotAllowedException>()
            .WithMessage("*own administrator role*");
    }

    [Fact]
    public async Task UpdateRole_KeepingYourOwnRole_ShouldReturnNoContent()
    {
        _repositoryMock
            .Setup(r => r.UpdateRoleAsync(1, UserRole.Admin, CancellationToken.None))
            .Returns(Task.CompletedTask);

        var result = await _sut.UpdateRole(1, new UserRoleUpdateModel { Role = UserRole.Admin }, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task UpdateRole_WithNonExistingUser_ShouldThrowEntityNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.UpdateRoleAsync(99, UserRole.Admin, CancellationToken.None))
            .ThrowsAsync(new EntityNotFoundException());

        Func<Task> action = () => _sut.UpdateRole(99, new UserRoleUpdateModel { Role = UserRole.Admin }, CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }
}
