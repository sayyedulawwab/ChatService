using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace ChatService.Infrastructure.Data;

public sealed class MongoDbContext : IDisposable
{
    private readonly MongoClient _client;
    private readonly IMongoDatabase _database;

    static MongoDbContext()
    {
        // Mapping lives here so the Domain stays free of MongoDB attributes.
        var guids = new GuidSerializer(GuidRepresentation.Standard);
        var strings = new StringSerializer();

        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<ConversationId, Guid>(id => id.Value, value => new ConversationId(value), guids));
        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<MessageId, Guid>(id => id.Value, value => new MessageId(value), guids));
        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<UserId, Guid>(id => id.Value, value => new UserId(value), guids));
        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<RoomId, Guid>(id => id.Value, value => new RoomId(value), guids));

        // A stored value that fails its own rules is a bug, so .Value throwing there is intended.
        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<UserName, string>(name => name.Value, value => UserName.Create(value).Value, strings));
        BsonSerializer.TryRegisterSerializer(new ValueObjectSerializer<MessageContent, string>(content => content.Value, value => MessageContent.Create(value).Value, strings));

        // Ids are made in the domain, so no id generator is set.
        BsonClassMap.TryRegisterClassMap<Entity<ConversationId>>(map => map.MapIdMember(entity => entity.Id));
        BsonClassMap.TryRegisterClassMap<Entity<MessageId>>(map => map.MapIdMember(entity => entity.Id));
        BsonClassMap.TryRegisterClassMap<Conversation>(map => map.AutoMap());
        BsonClassMap.TryRegisterClassMap<Message>(map => map.AutoMap());
    }

    public MongoDbContext(string connectionString, string databaseName)
    {
        _client = new MongoClient(connectionString);
        _database = _client.GetDatabase(databaseName);

        CreateIndexes();
    }

    public IMongoCollection<Conversation> Conversations => _database.GetCollection<Conversation>("conversations");

    public IMongoCollection<Message> Messages => _database.GetCollection<Message>("messages");

    public IMongoDatabase Database => _database;

    public void Dispose() => _client.Dispose();

    private void CreateIndexes()
    {
        // One conversation per room. Partial, because direct conversations have no room id.
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(conversation => conversation.RoomId),
            new CreateIndexOptions<Conversation>
            {
                Name = "ux_room_conversation",
                Unique = true,
                PartialFilterExpression = Builders<Conversation>.Filter.Eq(conversation => conversation.IsGroup, true)
            }));

        // One conversation per pair of users. Partial on the field's type, so rooms (null) are left out.
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(conversation => conversation.DirectKey),
            new CreateIndexOptions<Conversation>
            {
                Name = "ux_direct_conversation",
                Unique = true,
                PartialFilterExpression = Builders<Conversation>.Filter.Type(conversation => conversation.DirectKey, BsonType.String)
            }));

        // Direct conversations of a user (multikey over the two participants).
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(conversation => conversation.Participants),
            new CreateIndexOptions { Name = "ix_participants" }));

        // History pages: newest first within a conversation. UUIDv7 ids increase with time, so they break ties.
        Messages.Indexes.CreateOne(new CreateIndexModel<Message>(
            Builders<Message>.IndexKeys
                .Ascending(message => message.ConversationId)
                .Descending(message => message.CreatedOnUtc)
                .Descending(message => message.Id),
            new CreateIndexOptions { Name = "ix_conversation_created" }));
    }
}
