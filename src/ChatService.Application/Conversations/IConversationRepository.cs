using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Conversations;

// Conversations live in MongoDB, outside the PostgreSQL unit of work, so every write here is stored at once.
public interface IConversationRepository
{
    /// <summary>
    /// Stores a room conversation unless that room already has one, and returns the stored one.
    /// Safe to call concurrently: a unique index on the room id decides the winner.
    /// </summary>
    Task<Conversation> AddRoomConversationIfMissingAsync(Conversation conversation, CancellationToken cancellationToken);

    /// <summary>
    /// Same as <see cref="AddRoomConversationIfMissingAsync"/> for a direct conversation: a unique index on
    /// <see cref="Conversation.DirectKey"/> keeps one conversation per pair of users.
    /// </summary>
    Task<Conversation> AddDirectConversationIfMissingAsync(Conversation conversation, CancellationToken cancellationToken);

    /// <summary>Stores a room conversation if missing; returns false instead of throwing when the store is unavailable.</summary>
    Task<bool> TryAddRoomConversationAsync(Conversation conversation, CancellationToken cancellationToken);

    Task MarkActivityAsync(Conversation conversation, CancellationToken cancellationToken);

    Task<Conversation?> GetByRoomIdAsync(RoomId roomId, CancellationToken cancellationToken);

    Task<Conversation?> GetDirectAsync(UserId firstUserId, UserId secondUserId, CancellationToken cancellationToken);

    /// <summary>The user's direct conversations, most recently active first.</summary>
    Task<IReadOnlyList<Conversation>> GetDirectForUserAsync(UserId userId, CancellationToken cancellationToken);
}
