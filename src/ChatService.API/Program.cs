using Asp.Versioning;
using ChatService.API;
using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.Application;
using ChatService.Infrastructure;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddPresentation(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1);
    options.ReportApiVersions = true;
    // The version is part of every route (api/v1/...), so the URL is the only place it is read from.
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'V";
    options.SubstituteApiVersionInUrl = true;
});

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerWithUi();
    await app.PrepareDevelopmentDatabaseAsync();
}

app.UseExceptionHandler();
// Responses the framework ends without a body (401 and 403 from authentication, 404 for an unknown route)
// get a ProblemDetails body too, so clients parse every error the same way.
app.UseStatusCodePages();

// CORS must run before authentication so preflight requests aren't rejected.
app.UseCors(ChatService.API.DependencyInjection.CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
// The JWT handler reads the hub's token from the query string on this path only (JwtBearerOptionsSetup.HubPath).
app.MapHub<ChatHub>("/chat");

// Anonymous liveness and readiness probe. The default response is the plain text status
// (Healthy, Unhealthy) with 200 or 503, and nothing else.
app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();
