namespace ChatService.Domain.Users;
public interface IUserRepository
{
    void Add(User user);
    void Update(User user);
    void Remove(User user);
    Task<User?> GetByEmail(string email);
    Task<User?> GetById(long id);
    Task<List<User>> GetByIds(IReadOnlyCollection<long> ids);
    Task<List<User>> Search(string? term, long excludeUserId, int limit);
}
