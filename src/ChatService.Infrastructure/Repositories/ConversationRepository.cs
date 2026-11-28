using ChatService.Application.Conversations;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using ChatService.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Repositories;

internal sealed partial class ConversationRepository(MongoDbContext context, ILogger<ConversationRepository> logger)
    : IConversationRepository
{
    private readonly IMongoCollection<Conversation> _conversations = context.Conversations;

    public Task<Conversation> AddRoomConversationIfMissingAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        RoomId roomId = conversation.RoomId
            ?? throw new ArgumentException("Only a room conversation can be added this way.", nameof(conversation));

        return InsertOrGetExistingAsync(conversation, () => GetByRoomIdAsync(roomId, cancellationToken), cancellationToken);
    }

    public Task<Conversation> AddDirectConversationIfMissingAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        if (conversation.IsGroup)
        {
            throw new ArgumentException("Only a direct conversation can be added this way.", nameof(conversation));
        }

        return InsertOrGetExistingAsync(
            conversation,
            () => GetDirectAsync(conversation.Participants[0], conversation.Participants[1], cancellationToken),
            cancellationToken);
    }

    public async Task<bool> TryAddRoomConversationAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        try
        {
            await AddRoomConversationIfMissingAsync(conversation, cancellationToken);

            return true;
        }
        catch (MongoException ex)
        {
            LogRoomConversationNotStored(logger, ex, conversation.RoomId?.Value);

            return false;
        }
    }

    public Task MarkActivityAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        // Only moves forward: two messages saved out of order keep the later time.
        FilterDefinition<Conversation> filter = Builders<Conversation>.Filter.Eq(existing => existing.Id, conversation.Id)
            & Builders<Conversation>.Filter.Lt(existing => existing.UpdatedOnUtc, conversation.UpdatedOnUtc);

        UpdateDefinition<Conversation> update = Builders<Conversation>.Update.Set(existing => existing.UpdatedOnUtc, conversation.UpdatedOnUtc);

        return _conversations.UpdateOneAsync(filter, update, cancellationToken: cancellationToken);
    }

    public async Task<Conversation?> GetByRoomIdAsync(RoomId roomId, CancellationToken cancellationToken)
    {
        FilterDefinition<Conversation> filter = Builders<Conversation>.Filter.Eq(conversation => conversation.IsGroup, true)
            & Builders<Conversation>.Filter.Eq(conversation => conversation.RoomId, roomId);

        return await _conversations.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Conversation?> GetDirectAsync(UserId firstUserId, UserId secondUserId, CancellationToken cancellationToken)
    {
        FilterDefinition<Conversation> filter = Builders<Conversation>.Filter.Eq(
            conversation => conversation.DirectKey,
            Conversation.DirectKeyFor(firstUserId, secondUserId));

        return await _conversations.Find(filter).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Conversation>> GetDirectForUserAsync(UserId userId, CancellationToken cancellationToken)
    {
        FilterDefinition<Conversation> filter = Builders<Conversation>.Filter.Eq(conversation => conversation.IsGroup, false)
            & Builders<Conversation>.Filter.AnyEq(conversation => conversation.Participants, userId);

        return await _conversations.Find(filter)
            .SortByDescending(conversation => conversation.UpdatedOnUtc)
            .ToListAsync(cancellationToken);
    }

    // Insert, and if a unique index says another request stored it first, return that one.
    private async Task<Conversation> InsertOrGetExistingAsync(Conversation conversation, Func<Task<Conversation?>> getExisting, CancellationToken cancellationToken)
    {
        try
        {
            await _conversations.InsertOneAsync(conversation, options: null, cancellationToken);

            return conversation;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return await getExisting()
                ?? throw new InvalidOperationException("The conversation vanished after a duplicate-key insert.", ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not store the conversation for room {RoomId}; the first message will create it")]
    private static partial void LogRoomConversationNotStored(ILogger logger, Exception exception, Guid? roomId);
}
