using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Users;

public sealed class User : Entity<UserId>
{
    private User(UserId id, UserName name, Email email, string passwordHash, DateTime createdOnUtc) : base(id)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        CreatedOnUtc = createdOnUtc;
    }

    public UserName Name { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }

    public static User Create(UserName name, Email email, string passwordHash, DateTime createdOnUtc)
    {
        return new User(UserId.New(), name, email, passwordHash, createdOnUtc);
    }

    // Used when the stored hash was made with an older work factor and is replaced at login.
    public void UpdatePasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
    }
}
