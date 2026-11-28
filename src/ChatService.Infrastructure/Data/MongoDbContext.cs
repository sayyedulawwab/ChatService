using ChatService.Domain.Conversations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.IdGenerators;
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
        BsonClassMap.TryRegisterClassMap<Conversation>(map =>
        {
            map.AutoMap();
            map.MapIdMember(c => c.Id)
                .SetIdGenerator(StringObjectIdGenerator.Instance)
                .SetSerializer(new StringSerializer(BsonType.ObjectId));
        });

        BsonClassMap.TryRegisterClassMap<Message>(map =>
        {
            map.AutoMap();
            map.MapIdMember(m => m.Id)
                .SetIdGenerator(StringObjectIdGenerator.Instance)
                .SetSerializer(new StringSerializer(BsonType.ObjectId));
        });
    }

    public MongoDbContext(string connectionString, string databaseName)
    {
        _client = new MongoClient(connectionString);
        _database = _client.GetDatabase(databaseName);
        CreateIndexes();
    }

    public void Dispose() => _client.Dispose();

    public IMongoCollection<Conversation> Conversations => _database.GetCollection<Conversation>("Conversations");
    public IMongoCollection<Message> Messages => _database.GetCollection<Message>("Messages");

    public IMongoCollection<TEntity> GetCollection<TEntity>(string collectionName)
    {
        return _database.GetCollection<TEntity>(collectionName);
    }

    private void CreateIndexes()
    {
        // Databases created before the unique room index have a plain RoomId_1 index with the same
        // key; drop it so the unique one below can be created.
        var existingIndexNames = Conversations.Indexes.List().ToList()
            .Select(index => index["name"].AsString);
        if (existingIndexNames.Contains("RoomId_1"))
        {
            Conversations.Indexes.DropOne("RoomId_1");
        }

        // One conversation per room. Partial, because direct conversations have no room id.
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(c => c.RoomId),
            new CreateIndexOptions<Conversation>
            {
                Name = "ux_room_conversation",
                Unique = true,
                PartialFilterExpression = Builders<Conversation>.Filter.Eq(c => c.IsGroup, true)
            }));

        // One conversation per pair of users. Partial on the field's type, so rooms (null) and
        // direct conversations stored before the field existed are left out.
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(c => c.DirectKey),
            new CreateIndexOptions<Conversation>
            {
                Name = "ux_direct_conversation",
                Unique = true,
                PartialFilterExpression = Builders<Conversation>.Filter.Type(c => c.DirectKey, BsonType.String)
            }));

        // Direct conversations of a user (multikey over the two participants).
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(
            Builders<Conversation>.IndexKeys.Ascending(c => c.Participants),
            new CreateIndexOptions { Name = "ix_participants" }));

        // History pages: newest first within a conversation.
        Messages.Indexes.CreateOne(new CreateIndexModel<Message>(
            Builders<Message>.IndexKeys.Ascending(m => m.ConversationId).Descending(m => m.CreatedOn).Descending(m => m.Id),
            new CreateIndexOptions { Name = "ix_conversation_created" }));
    }
}