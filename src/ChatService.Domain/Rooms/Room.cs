namespace ChatService.Domain.Rooms;

public class Room
{
    private Room(string name, string? passwordHash, string inviteCode, DateTime createdOn)
    {
        Name = name;
        PasswordHash = passwordHash;
        InviteCode = inviteCode;
        CreatedOn = createdOn;
    }

    public long Id { get; private set; }
    public string Name { get; private set; }
    public string? PasswordHash { get; private set; } // null for a public room
    public string InviteCode { get; private set; }
    public DateTime CreatedOn { get; private set; }
    public List<Member> Members { get; private set; } = [];

    public bool IsPrivate => PasswordHash is not null;

    public static Room Create(string name, string? passwordHash, string inviteCode, DateTime createdOn)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A room needs a name.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(inviteCode))
        {
            throw new ArgumentException("A room needs an invite code.", nameof(inviteCode));
        }

        return new Room(name.Trim(), passwordHash, inviteCode, createdOn);
    }

    public bool IsMember(long userId) => Members.Exists(member => member.UserId == userId);

    public Member AddMember(long userId, Role role, DateTime joinedOn)
    {
        if (IsMember(userId))
        {
            throw new InvalidOperationException(RoomErrors.MemberAlreadyExists.description);
        }

        var member = Member.Create(userId, Id, role, joinedOn);

        Members.Add(member);

        return member;
    }

    public void RemoveMember(long userId)
    {
        var member = Members.Find(member => member.UserId == userId)
            ?? throw new InvalidOperationException(RoomErrors.NotMember.description);

        Members.Remove(member);
    }
}
