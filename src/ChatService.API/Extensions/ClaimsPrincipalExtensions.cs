using System.Security.Claims;

namespace ChatService.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The signed-in user's id, from the token's NameIdentifier claim. Only for [Authorize] endpoints and the hub.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        string value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The authenticated user has no NameIdentifier claim.");

        return Guid.Parse(value);
    }
}
