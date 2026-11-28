namespace ChatService.Domain.Conversations;

public interface IMessageRepository
{
    /// <summary>Returns messages newest first: <paramref name="skip"/> skips the newest ones.</summary>
    Task<List<Message>> GetLatestByConversationIdAsync(string conversationId, int skip, int limit);
    Task<Message?> GetLastAsync(string conversationId);
    Task AddAsync(Message message);
    Task UpdateAsync(string id, Message message);
    Task RemoveAsync(string id);
}
