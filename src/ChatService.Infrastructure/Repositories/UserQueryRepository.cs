using ChatService.Application.Users;
using Dapper;
using Npgsql;

namespace ChatService.Infrastructure.Repositories;

internal sealed class UserQueryRepository(NpgsqlDataSource dataSource) : IUserQueryRepository
{
    private const string AllUsersSql = """
        SELECT id AS Id, name AS Name
        FROM users
        WHERE id <> @ExcludeUserId
        ORDER BY name, id
        LIMIT @Limit
        """;

    // The term is text to find, not a pattern: \, % and _ are escaped in the parameter.
    private const string NameMatchSql = """
        SELECT id AS Id, name AS Name
        FROM users
        WHERE id <> @ExcludeUserId AND name ILIKE '%' || @Term || '%' ESCAPE '\'
        ORDER BY name, id
        LIMIT @Limit
        """;

    public async Task<IReadOnlyList<UserResponse>> SearchByNameAsync(string? term, Guid excludeUserId, int limit, CancellationToken cancellationToken)
    {
        // A pooled connection, opened asynchronously; disposing it returns it to the pool.
        await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);

        string sql = string.IsNullOrEmpty(term) ? AllUsersSql : NameMatchSql;

        var parameters = new
        {
            Term = term is null ? null : EscapeLikePattern(term),
            ExcludeUserId = excludeUserId,
            Limit = limit
        };

        IEnumerable<UserResponse> users = await connection.QueryAsync<UserResponse>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return users.AsList();
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
