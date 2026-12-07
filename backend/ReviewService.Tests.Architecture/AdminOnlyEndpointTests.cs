using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using ReviewService.API.Controllers;
using ReviewService.Application.Models;
using ReviewService.Domain.Models;

namespace ReviewService.Tests.Architecture;

/// <summary>
/// The API writes are administrator-only. The rule lives in attributes, which no
/// compiler check protects, so a missing attribute would silently let any
/// signed-in user add an item or a category again.
/// </summary>
public class AdminOnlyEndpointTests
{
    public static TheoryData<string, string> AdminOnlyActions => new()
    {
        { nameof(CategoryController), nameof(CategoryController.Create) },
        { nameof(CategoryController), nameof(CategoryController.Update) },
        { nameof(CategoryController), nameof(CategoryController.Delete) },
        { nameof(GenreController), nameof(GenreController.GetForManagement) },
        { nameof(GenreController), nameof(GenreController.GetForManagementById) },
        { nameof(GenreController), nameof(GenreController.Create) },
        { nameof(GenreController), nameof(GenreController.Update) },
        { nameof(GenreController), nameof(GenreController.Delete) },
        { nameof(ItemController), nameof(ItemController.Create) },
        { nameof(ItemController), nameof(ItemController.Update) },
        { nameof(ItemController), nameof(ItemController.Delete) },
        { nameof(AdminController), nameof(AdminController.GetAll) },
        { nameof(AdminController), nameof(AdminController.UpdateRole) },
        { nameof(ImageSearchController), nameof(ImageSearchController.Search) },
        { nameof(ImageSearchController), nameof(ImageSearchController.GetCategories) }
    };

    public static TheoryData<string, string> AnonymousActions => new()
    {
        { nameof(ItemController), nameof(ItemController.Search) },
        { nameof(ItemController), nameof(ItemController.GetById) },
        { nameof(ItemController), nameof(ItemController.GetReviewsByItemId) },
        { nameof(CategoryController), nameof(CategoryController.GetAll) },
        { nameof(GenreController), nameof(GenreController.GetAll) }
    };

    [Theory]
    [MemberData(nameof(AdminOnlyActions))]
    public void WriteActions_ShouldRequireTheAdministratorRole(string controller, string action)
    {
        // Reading the role from the action or from the controller type mirrors the
        // way MVC resolves it, so either placement keeps the endpoint protected.
        var method = Method(controller, action);

        var authorize = method.GetCustomAttribute<AuthorizeAttribute>(inherit: false)
                        ?? method.DeclaringType!.GetCustomAttribute<AuthorizeAttribute>(inherit: false);

        authorize.Should().NotBeNull($"{controller}.{action} must require the administrator role");
        authorize!.Roles.Should().Be(UserRole.Admin);
    }

    [Theory]
    [MemberData(nameof(AnonymousActions))]
    public void BrowsingActions_ShouldStayAnonymous(string controller, string action)
    {
        // Anyone can read the catalogue; only writing to it needs a role.
        Method(controller, action)
            .GetCustomAttribute<AllowAnonymousAttribute>(inherit: false)
            .Should().NotBeNull($"{controller}.{action} must stay readable without a session");
    }

    private static MethodInfo Method(string controller, string action) =>
        controller switch
        {
            nameof(CategoryController) => typeof(CategoryController).GetMethod(action)!,
            nameof(GenreController) => typeof(GenreController).GetMethod(action)!,
            nameof(ItemController) => typeof(ItemController).GetMethod(action)!,
            nameof(AdminController) => typeof(AdminController).GetMethod(action)!,
            nameof(ImageSearchController) => typeof(ImageSearchController).GetMethod(action)!,
            _ => throw new ArgumentOutOfRangeException(nameof(controller), controller, null)
        };
}
