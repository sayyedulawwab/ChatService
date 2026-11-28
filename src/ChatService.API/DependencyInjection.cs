using ChatService.API.Hubs;
using ChatService.API.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace ChatService.API;

public static class DependencyInjection
{
    public const string CorsPolicyName = "ChatClient";

    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOpenApi(options => options.AddSchemaTransformer<NonNullablePropertiesRequiredTransformer>().AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Enter a valid JSON web token here",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "Bearer"
            };
            document.Security =
            [
                new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                }
            ];

            return Task.CompletedTask;
        }));

        // Every failure is a ProblemDetails (ErrorMappingExtensions), so the OpenAPI document says so once
        // for every action, and the generated client types its errors.
        services.AddControllers(options => options.Filters.Add(new ProducesDefaultResponseTypeAttribute(typeof(ProblemDetails))));
        services.AddEndpointsApiExplorer();
        services.AddAuthRateLimiting();
        services.AddExceptionHandler<ExceptionHandler>();
        services.AddProblemDetails();

        services.AddSignalR();
        services.AddSingleton<PresenceTracker>();

        // The browser client sends the refresh-token cookie, so credentials are allowed, which in turn
        // needs an explicit list of origins (never "*"). Outside Development the list comes from configuration.
        string[] allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options => options.AddPolicy(CorsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()));

        return services;
    }
}
