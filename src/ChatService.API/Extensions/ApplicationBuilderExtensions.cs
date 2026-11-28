namespace ChatService.API.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseSwaggerWithUi(this WebApplication app)
    {
        app.MapOpenApi();

        // The document comes from Microsoft.AspNetCore.OpenApi; Swagger UI only renders it.
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Chat API V1"));

        return app;
    }
}
