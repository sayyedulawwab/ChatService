using ChatService.Domain.Conversations;
using ChatService.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Repositories;

public class ConversationRepository : IConversationRepository
{
    private readonly IMongoCollection<Conversation> ConversationCollection;
    private readonly ILogger<ConversationRepository> _logger;

    public ConversationRepository(MongoDbContext context, ILogger<ConversationRepository> logger)
    {
        ConversationCollection = context.Conversations;
        _logger = logger;
    }

    public async Task AddAsync(Conversation conversation)
    {
        await ConversationCollection.InsertOneAsync(conversation, null);
    }

    public async Task<Conversation> AddRoomConversationIfMissing(Conversation conversation)
    {
        var roomId = conversation.RoomId
            ?? throw new ArgumentException("Only a room conversation can be added this way.", nameof(conversation));

        return await InsertOrGetExisting(conversation, () => GetByRoomId(roomId));
    }

    public async Task<Conversation> AddDirectConversationIfMissing(Conversation conversation)
    {
        if (conversation.IsGroup)
        {
            throw new ArgumentException("Only a direct conversation can be added this way.", nameof(conversation));
        }

        return await InsertOrGetExisting(
            conversation,
            () => GetDirect(conversation.Participants[0], conversation.Participants[1]));
    }

    public async Task<bool> TryAddRoomConversation(Conversation conversation)
    {
        try
        {
            await AddRoomConversationIfMissing(conversation);
            return true;
        }
        catch (MongoException ex)
        {
            _logger.LogWarning(ex, "Could not store the conversation for room {RoomId}; the first message will create it.", conversation.RoomId);
            return false;
        }
    }

    // Insert, and if a unique index says another request stored it first, return that one.
    private async Task<Conversation> InsertOrGetExisting(Conversation conversation, Func<Task<Conversation?>> getExisting)
    {
        try
        {
            await ConversationCollection.InsertOneAsync(conversation, null);
            return conversation;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return await getExisting()
                ?? throw new InvalidOperationException("The conversation vanished after a duplicate-key insert.", ex);
        }
    }

    public async Task RemoveAsync(string id)
    {
        var filter = Builders<Conversation>.Filter.Eq(e => e.Id, id);
        await ConversationCollection.DeleteOneAsync(filter);
    }

    public async Task UpdateAsync(string id, Conversation conversation)
    {
        var filter = Builders<Conversation>.Filter.Eq(e => e.Id, id);
        await ConversationCollection.ReplaceOneAsync(filter, conversation, new ReplaceOptions());
    }

    public async Task<Conversation?> GetByRoomId(long roomId)
    {
        var filter = Builders<Conversation>.Filter.Eq(e => e.IsGroup, true)
            & Builders<Conversation>.Filter.Eq(e => e.RoomId, roomId);
        return await ConversationCollection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<Conversation?> GetDirect(long firstUserId, long secondUserId)
    {
        // Participants are stored sorted, so the exact array identifies the pair (also for
        // conversations stored before DirectKey existed).
        List<long> participants = [Math.Min(firstUserId, secondUserId), Math.Max(firstUserId, secondUserId)];

        var filter = Builders<Conversation>.Filter.Eq(e => e.IsGroup, false)
            & Builders<Conversation>.Filter.Eq(e => e.Participants, participants);
        return await ConversationCollection.Find(filter).SortBy(e => e.CreatedOn).FirstOrDefaultAsync();
    }

    public async Task<List<Conversation>> GetDirectForUser(long userId)
    {
        var filter = Builders<Conversation>.Filter.Eq(e => e.IsGroup, false)
            & Builders<Conversation>.Filter.AnyEq(e => e.Participants, userId);
        return await ConversationCollection.Find(filter)
            .SortByDescending(e => e.UpdatedOn)
            .ToListAsync();
    }
}
