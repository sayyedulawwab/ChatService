namespace ChatService.Application.Users;

// The name search uses PostgreSQL's ILIKE, which is provider SQL, so it lives in Infrastructure.
public interface IUserQueryRepository
{
    /// <summary>Users whose name contains <paramref name="term"/> (any case), by name, without <paramref name="excludeUserId"/>.</summary>
    Task<IReadOnlyList<UserResponse>> SearchByNameAsync(string? term, Guid excludeUserId, int limit, CancellationToken cancellationToken);
}
