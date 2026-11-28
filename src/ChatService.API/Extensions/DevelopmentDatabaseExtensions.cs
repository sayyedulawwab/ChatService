using ChatService.Application.Abstractions.Auth;
using ChatService.Infrastructure;
using ChatService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatService.API.Extensions;

internal static class DevelopmentDatabaseExtensions
{
    /// <summary>
    /// Development only: brings the local database to the latest migration and fills an empty one with sample data.
    /// Any other environment must migrate before the app starts, never at startup.
    /// </summary>
    public static async Task PrepareDevelopmentDatabaseAsync(this WebApplication app)
    {
        await using AsyncServiceScope scope = app.Services.CreateAsyncScope();

        ApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await dbContext.Database.MigrateAsync();

        // Seed only an empty database: the seeded accounts have fixed emails, and the unique email index would reject them twice.
        bool hasUsers = await dbContext.Users.AnyAsync();

        if (!hasUsers)
        {
            await DataSeeder.SeedAsync(
                dbContext,
                scope.ServiceProvider.GetRequiredService<IAuthService>(),
                scope.ServiceProvider.GetRequiredService<TimeProvider>());
        }
    }
}
