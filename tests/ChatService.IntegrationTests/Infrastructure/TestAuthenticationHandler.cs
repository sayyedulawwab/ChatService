using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatService.IntegrationTests.Infrastructure;

/// <summary>
/// Signs a request in as the user named in its headers, so tests that aren't about auth skip the login.
/// The user must exist in the database: handlers load it (a message copies the sender's name).
/// </summary>
internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string AuthenticationScheme = "Test";
    public const string UserIdHeaderName = "X-Test-User-Id";
    public const string UserNameHeaderName = "X-Test-User-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Guid.TryParse(Request.Headers[UserIdHeaderName], out Guid userId))
        {
            return Task.FromResult(AuthenticateResult.Fail($"The {UserIdHeaderName} header is missing."));
        }

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, Request.Headers[UserNameHeaderName].ToString())
        ];

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationScheme));

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, AuthenticationScheme)));
    }
}
