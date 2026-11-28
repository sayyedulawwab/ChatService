using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Abstractions.Data;

// Handlers load and save the PostgreSQL aggregates through the DbContext directly.
// Conversations and messages live in MongoDB, behind IConversationRepository and IMessageRepository.
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Room> Rooms { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
