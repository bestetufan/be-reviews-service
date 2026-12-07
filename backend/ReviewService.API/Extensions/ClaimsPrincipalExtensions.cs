using System.Security.Claims;

namespace ReviewService.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static long GetUserId(this ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        ArgumentNullException.ThrowIfNull(userId);

        return long.Parse(userId);
    }
}