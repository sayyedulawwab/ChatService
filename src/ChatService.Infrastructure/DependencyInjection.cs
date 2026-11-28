using System.Reflection;
using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Conversations;
using ChatService.Application.Users;
using ChatService.Infrastructure.Auth;
using ChatService.Infrastructure.Data;
using ChatService.Infrastructure.Health;
using ChatService.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace ChatService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // .NET's own clock abstraction. Handlers take TimeProvider, so a test can pass a fixed clock instead.
        services.AddSingleton(TimeProvider.System);

        AddPersistence(services, configuration);
        AddAuthentication(services);

        // Status only: the endpoint is anonymous, so it never reports details or exceptions.
        // Both stores are required (rooms and users in one, messages in the other), so either one down is Unhealthy.
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database")
            .AddCheck<MongoHealthCheck>("mongo", timeout: TimeSpan.FromSeconds(2));

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        // Read when first resolved, not at registration: build-time OpenAPI generation boots the app
        // without any environment config and never touches the database.
        string GetConnectionString() => configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Database' is not configured.");

        // PostgreSQL: users, refresh tokens, rooms and members.
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(GetConnectionString()).UseSnakeCaseNamingConvention());
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        // Hand-written SQL goes through Dapper on this pooled data source (UserQueryRepository).
        services.AddSingleton(_ => NpgsqlDataSource.Create(GetConnectionString()));
        services.AddScoped<IUserQueryRepository, UserQueryRepository>();

        // MongoDB: conversations and messages. One client for the app's lifetime; it owns the connection pool.
        services.AddOptions<MongoDatabaseOptions>().BindConfiguration(MongoDatabaseOptions.SectionName);
        services.AddSingleton(serviceProvider =>
        {
            MongoDatabaseOptions settings = serviceProvider.GetRequiredService<IOptions<MongoDatabaseOptions>>().Value;

            return new MongoDbContext(settings.ConnectionString, settings.DatabaseName);
        });

        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
    }

    private static void AddAuthentication(IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.ConfigureOptions<JwtOptionsSetup>();

        // Fail at startup, not on the first login, when the key is missing or too short.
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        OptionsBuilder<JwtOptions> jwtOptionsBuilder = services.AddOptions<JwtOptions>();

        // The build-time OpenAPI step boots the app without any configuration, so it is the one host that skips the check.
        if (Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
        {
            jwtOptionsBuilder.ValidateOnStart();
        }

        services.ConfigureOptions<JwtBearerOptionsSetup>();
        services.AddSingleton<IJwtService, JwtService>();

        services.AddOptions<PasswordHashingOptions>()
            .BindConfiguration("PasswordHashing")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IAuthService, AuthService>();
    }
}
