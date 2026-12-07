using System.Reflection;
using FluentAssertions;
using ReviewService.Application.Users;

namespace ReviewService.Tests.Unit.Users;

/// <summary>
/// The username doubles as the first segment of the public profile URL, so a
/// handle that matches a real top-level route would be shadowed by that route.
/// The reserved set and the frontend router have to stay in step.
/// </summary>
public class UsernamePolicyReservedRouteTests
{
    [Fact]
    public void Forbidden_ShouldCoverEveryTopLevelRouteInTheFrontendApp()
    {
        var appDirectory = FindFrontendAppDirectory();
        var forbidden = ReadForbiddenNames();

        var routes = Directory
            .EnumerateDirectories(appDirectory)
            .Select(directory => Path.GetFileName(directory))
            .Where(IsLiteralRouteSegment)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        routes.Should().NotBeEmpty();

        // A route the policy already refuses for its shape (for example a
        // hyphen) can never collide with a username, so it needs no entry in
        // the set. Validate also rejects the names that are already reserved,
        // which leaves exactly the routes that would still be accepted.
        var missing = routes
            .Where(route => UsernamePolicy.Validate(route) is null)
            .Where(route => !forbidden.Contains(route))
            .ToList();

        missing.Should().BeEmpty(
            $"every format-valid top-level route in {appDirectory} must also be a reserved username: {string.Join(", ", missing)}");
    }

    private static HashSet<string> ReadForbiddenNames()
    {
        var field = typeof(UsernamePolicy).GetField(
            "Forbidden",
            BindingFlags.NonPublic | BindingFlags.Static);

        field.Should().NotBeNull("UsernamePolicy should keep its reserved names in one set");

        return (HashSet<string>)field!.GetValue(null)!;
    }

    // Route groups and private folders do not add a URL segment, and a dynamic
    // segment has no fixed name to reserve.
    private static bool IsLiteralRouteSegment(string name) =>
        !name.StartsWith('(') &&
        !name.StartsWith('_') &&
        !name.StartsWith('[') &&
        !name.StartsWith('.');

    private static string FindFrontendAppDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, "frontend", "review-app", "app");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not find frontend/review-app/app above the test output directory.");
    }
}
