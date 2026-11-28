using ChatService.Domain.Users;
using ChatService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Infrastructure.Repositories;
internal sealed class UserRepository : IUserRepository
{
    private readonly EfDbContext _dbContext;

    public UserRepository(EfDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(User user)
    {
        _dbContext.Set<User>().Add(user);
    }

    public async Task<User?> GetById(long id)
    {
        var user = await _dbContext.Set<User>().FindAsync(id);

        return user;
    }

    public async Task<User?> GetByEmail(string email)
    {
        var user = await _dbContext.Set<User>().Where(user => user.Email == email).FirstOrDefaultAsync();

        return user;
    }

    public async Task<List<User>> GetByIds(IReadOnlyCollection<long> ids)
    {
        return await _dbContext.Set<User>()
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToListAsync();
    }

    public async Task<List<User>> Search(string? term, long excludeUserId, int limit)
    {
        var query = _dbContext.Set<User>()
            .AsNoTracking()
            .Where(user => user.Id != excludeUserId);

        if (!string.IsNullOrEmpty(term))
        {
            var pattern = $"%{EscapeLikePattern(term)}%";
            // Name only: matching emails would let any user test whether an address is registered.
            query = query.Where(user => EF.Functions.ILike(user.Name, pattern, "\\"));
        }

        return await query
            .OrderBy(user => user.Name)
            .Take(limit)
            .ToListAsync();
    }

    private static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    public void Remove(User user)
    {
        _dbContext.Set<User>().Remove(user);
    }

    public void Update(User user)
    {
        _dbContext.Set<User>().Update(user);
    }
}
