using ChatService.Application.Users;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Infrastructure.Repositories;

internal sealed class UserQueryRepository(ApplicationDbContext dbContext) : IUserQueryRepository
{
    public async Task<IReadOnlyList<UserResponse>> SearchByNameAsync(string? term, Guid excludeUserId, int limit, CancellationToken cancellationToken)
    {
        IQueryable<User> users = string.IsNullOrEmpty(term)
            ? dbContext.Users
            // The name is a value object, so LINQ can't call ILIKE on it; FromSql sends the pattern as a parameter.
            : dbContext.Users.FromSql($"SELECT * FROM users WHERE name ILIKE {"%" + EscapeLikePattern(term) + "%"} ESCAPE '\\'");

        var excluded = new UserId(excludeUserId);

        List<User> matches = await users
            .AsNoTracking()
            .Where(user => user.Id != excluded)
            .OrderBy(user => user.Name)
            .ThenBy(user => user.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return matches.ConvertAll(user => new UserResponse { Id = user.Id.Value, Name = user.Name.Value });
    }

    // Matches the term as plain text: \, % and _ would otherwise act as LIKE syntax.
    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
