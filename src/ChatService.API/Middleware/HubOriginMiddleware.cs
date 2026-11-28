using System.Net;
using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace ChatService.API.Middleware;

/// <summary>
/// Closes the gap the CSRF header can't: a WebSocket handshake is a GET, browsers apply no CORS to it, and it
/// carries the auth cookie. A page on a sibling subdomain (same site, so SameSite lets the cookie through)
/// could open the hub as the user and read their messages. Browsers send Origin on every hub request
/// (negotiate and the WebSocket handshake), so one from an origin outside the ChatClient CORS policy is
/// refused. A request without Origin isn't from a browser page, so it can't ride on the user's cookies.
/// </summary>
internal sealed class HubOriginMiddleware(RequestDelegate next, ICorsPolicyProvider corsPolicyProvider)
{
    private static readonly Error OriginNotAllowed = new(
        "Request.OriginNotAllowed",
        "The chat hub only accepts connections from the chat client's origin",
        HttpStatusCode.Forbidden);

    public async Task InvokeAsync(HttpContext context)
    {
        string? origin = context.Request.Headers[HeaderNames.Origin];

        if (!string.IsNullOrEmpty(origin) && context.Request.Path.StartsWithSegments(ChatHub.Path, StringComparison.OrdinalIgnoreCase))
        {
            CorsPolicy? policy = await corsPolicyProvider.GetPolicyAsync(context, DependencyInjection.CorsPolicyName);

            if (policy is null || !policy.IsOriginAllowed(origin))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                await context.Response.WriteAsJsonAsync(
                    OriginNotAllowed.ToProblemDetails(),
                    options: null,
                    contentType: "application/problem+json",
                    context.RequestAborted);

                return;
            }
        }

        await next(context);
    }
}
