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
        var conversationIndex = Builders<Conversation>.IndexKeys.Ascending(c => c.RoomId);
        Conversations.Indexes.CreateOne(new CreateIndexModel<Conversation>(conversationIndex));

        var messageIndex = Builders<Message>.IndexKeys.Ascending(m => m.ConversationId);
        Messages.Indexes.CreateOne(new CreateIndexModel<Message>(messageIndex));
    }
}