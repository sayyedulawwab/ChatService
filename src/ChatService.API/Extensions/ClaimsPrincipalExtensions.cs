using System.Globalization;
using System.Security.Claims;

namespace ChatService.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static long GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The authenticated user has no NameIdentifier claim.");

        return long.Parse(value, CultureInfo.InvariantCulture);
    }
}
