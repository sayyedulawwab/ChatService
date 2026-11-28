using ChatService.Domain.Conversations;

namespace ChatService.Application.Conversations;

public interface IMessageRepository
{
    /// <summary>Returns messages newest first: <paramref name="skip"/> skips the newest ones.</summary>
    Task<IReadOnlyList<Message>> GetLatestAsync(ConversationId conversationId, int skip, int limit, CancellationToken cancellationToken);

    Task<Message?> GetLastAsync(ConversationId conversationId, CancellationToken cancellationToken);

    Task AddAsync(Message message, CancellationToken cancellationToken);
}
