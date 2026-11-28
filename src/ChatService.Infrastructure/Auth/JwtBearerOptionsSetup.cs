using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ChatService.Infrastructure.Auth;

internal sealed class JwtBearerOptionsSetup(IOptions<JwtOptions> jwtOptions)
    : IConfigureNamedOptions<JwtBearerOptions>
{
    // Must match the path the hub is mapped to in Program.cs.
    public const string HubPath = "/chat";

    public void Configure(JwtBearerOptions options)
    {
        // Tokens are validated by JsonWebTokenHandler (the default). The old JwtSecurityTokenHandler
        // stays off, and the claims keep the names JwtService wrote (ClaimTypes.NameIdentifier, Email, Name).
        options.UseSecurityTokenValidators = false;

        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidIssuer = jwtOptions.Value.Issuer,
            ValidAudience = jwtOptions.Value.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.Value.SecretKey)),
            // The default tolerance is 5 minutes, which would stretch a 15-minute token to 20.
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // Browsers can't set headers on WebSocket or server-sent-event requests, so the SignalR
        // client sends the token as the access_token query parameter. Accept it only on the hub path.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                string accessToken = context.Request.Query["access_token"].ToString();

                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments(HubPath, StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    }

    public void Configure(string? name, JwtBearerOptions options)
    {
        Configure(options);
    }
}
