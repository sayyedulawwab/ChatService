using ChatService.Application.Conversations;
using ChatService.Domain.Conversations;
using ChatService.Infrastructure.Data;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Repositories;

internal sealed class MessageRepository(MongoDbContext context) : IMessageRepository
{
    private readonly IMongoCollection<Message> _messages = context.Messages;

    public Task AddAsync(Message message, CancellationToken cancellationToken)
    {
        return _messages.InsertOneAsync(message, options: null, cancellationToken);
    }

    public async Task<IReadOnlyList<Message>> GetLatestAsync(ConversationId conversationId, int skip, int limit, CancellationToken cancellationToken)
    {
        FilterDefinition<Message> filter = Builders<Message>.Filter.Eq(message => message.ConversationId, conversationId);

        // The id breaks ties between messages created in the same millisecond (UUIDv7 ids increase).
        return await _messages.Find(filter)
            .SortByDescending(message => message.CreatedOnUtc)
            .ThenByDescending(message => message.Id)
            .Skip(skip)
            .Limit(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<Message?> GetLastAsync(ConversationId conversationId, CancellationToken cancellationToken)
    {
        IReadOnlyList<Message> messages = await GetLatestAsync(conversationId, 0, 1, cancellationToken);

        return messages.Count == 0 ? null : messages[0];
    }
}
