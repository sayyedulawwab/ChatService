using ChatService.Application.Abstractions.Auth;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Infrastructure.Data;

/// <summary>Development only: a few accounts and rooms to explore the app with. Every account's password is test1234.</summary>
public static class DataSeeder
{
    private static readonly string[] Names = ["Alice", "Bob", "Carol", "Dave", "Erin"];

    public static async Task SeedAsync(ApplicationDbContext dbContext, IAuthService authService, TimeProvider timeProvider)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // One hash for every seeded account: bcrypt is slow on purpose, and the dev password is the same for all of them.
        string passwordHash = authService.HashPassword("test1234");

        List<User> users =
        [
            .. Names.Select(name => User.Create(
                UserName.Create(name).Value,
                Email.Create($"{name}@example.com").Value,
                passwordHash,
                now))
        ];

        dbContext.Users.AddRange(users);

        var general = Room.Create(RoomName.Create("General").Value, null, "seed-general", users[0].Id, now);
        var random = Room.Create(RoomName.Create("Random").Value, null, "seed-random", users[1].Id, now);

        // Private: its password is test1234 too, and the invite code skips it.
        var lounge = Room.Create(RoomName.Create("Private lounge").Value, passwordHash, "seed-lounge", users[0].Id, now);

        foreach (User user in users.Skip(1))
        {
            general.AddMember(user.Id, now);
        }

        random.AddMember(users[2].Id, now);
        lounge.AddMember(users[1].Id, now);

        dbContext.Rooms.AddRange(general, random, lounge);

        await dbContext.SaveChangesAsync();
    }
}
