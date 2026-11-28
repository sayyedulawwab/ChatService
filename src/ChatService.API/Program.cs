using Asp.Versioning;
using ChatService.API;
using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.API.Middleware;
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

// CORS must run before the CSRF check and authentication so preflight requests aren't rejected.
app.UseCors(ChatService.API.DependencyInjection.CorsPolicyName);

// Before authentication: a request that could be forged from another site is rejected before anything runs.
app.UseMiddleware<CsrfHeaderMiddleware>();
app.UseMiddleware<HubOriginMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<ChatHub>(ChatHub.Path);

// Anonymous liveness and readiness probe. The default response is the plain text status
// (Healthy, Unhealthy) with 200 or 503, and nothing else.
app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();
