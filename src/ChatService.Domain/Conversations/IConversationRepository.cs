namespace ChatService.Domain.Conversations;

public interface IConversationRepository
{
    Task AddAsync(Conversation conversation);
    /// <summary>
    /// Stores a room conversation unless that room already has one, and returns the stored one.
    /// Safe to call concurrently: a unique index on the room id decides the winner.
    /// </summary>
    Task<Conversation> AddRoomConversationIfMissing(Conversation conversation);
    /// <summary>
    /// Same as <see cref="AddRoomConversationIfMissing"/> for a direct conversation: a unique index on
    /// <see cref="Conversation.DirectKey"/> keeps one conversation per pair of users.
    /// </summary>
    Task<Conversation> AddDirectConversationIfMissing(Conversation conversation);
    /// <summary>Stores a room conversation if missing; returns false instead of throwing when the store is unavailable.</summary>
    Task<bool> TryAddRoomConversation(Conversation conversation);
    Task UpdateAsync(string id, Conversation conversation);
    Task RemoveAsync(string id);
    Task<Conversation?> GetByRoomId(long roomId);
    Task<Conversation?> GetDirect(long firstUserId, long secondUserId);
    Task<List<Conversation>> GetDirectForUser(long userId);
}
