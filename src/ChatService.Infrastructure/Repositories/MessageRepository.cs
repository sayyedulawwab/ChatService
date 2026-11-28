using ChatService.Domain.Conversations;
using ChatService.Infrastructure.Data;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Repositories;

public class MessageRepository : IMessageRepository
{
    private readonly IMongoCollection<Message> MessageCollection;

    public MessageRepository(MongoDbContext context)
    {
        MessageCollection = context.Messages;
    }

    public async Task AddAsync(Message message)
    {
        await MessageCollection.InsertOneAsync(message, null);
    }

    public async Task RemoveAsync(string id)
    {
        var filter = Builders<Message>.Filter.Eq(e => e.Id, id);
        await MessageCollection.DeleteOneAsync(filter);
    }

    public async Task UpdateAsync(string id, Message message)
    {
        var filter = Builders<Message>.Filter.Eq(e => e.Id, id);
        await MessageCollection.ReplaceOneAsync(filter, message, new ReplaceOptions());
    }

    public async Task<List<Message>> GetLatestByConversationIdAsync(string conversationId, int skip, int limit)
    {
        var filter = Builders<Message>.Filter.Eq(m => m.ConversationId, conversationId);

        // Id breaks ties between messages created in the same millisecond (ObjectIds increase).
        return await MessageCollection.Find(filter)
                                      .SortByDescending(m => m.CreatedOn)
                                      .ThenByDescending(m => m.Id)
                                      .Skip(skip)
                                      .Limit(limit)
                                      .ToListAsync();
    }

    public async Task<Message?> GetLastAsync(string conversationId)
    {
        var messages = await GetLatestByConversationIdAsync(conversationId, 0, 1);

        return messages.FirstOrDefault();
    }
}
