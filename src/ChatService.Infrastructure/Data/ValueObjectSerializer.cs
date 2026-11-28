using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;

namespace ChatService.Infrastructure.Data;

/// <summary>
/// Stores a strongly typed id or single-value value object as its primitive (a Guid or a string),
/// so documents stay plain and the Domain needs no MongoDB attributes.
/// </summary>
internal sealed class ValueObjectSerializer<TValue, TPrimitive>(
    Func<TValue, TPrimitive> toPrimitive,
    Func<TPrimitive, TValue> fromPrimitive,
    IBsonSerializer<TPrimitive> primitiveSerializer)
    : SerializerBase<TValue>
    where TValue : class
{
    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, TValue value)
    {
        if (value is null)
        {
            context.Writer.WriteNull();
            return;
        }

        primitiveSerializer.Serialize(context, args, toPrimitive(value));
    }

    public override TValue Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
    {
        if (context.Reader.CurrentBsonType == BsonType.Null)
        {
            context.Reader.ReadNull();
            return null!;
        }

        return fromPrimitive(primitiveSerializer.Deserialize(context, args));
    }
}
