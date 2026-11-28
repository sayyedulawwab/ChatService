namespace ChatService.Domain.Conversations;

public class Conversation
{
    private Conversation(long? roomId, List<long> participants, bool isGroup, DateTime createdOn)
    {
        RoomId = roomId;
        Participants = participants;
        IsGroup = isGroup;
        DirectKey = isGroup ? null : DirectKeyFor(participants[0], participants[1]);
        CreatedOn = createdOn;
        UpdatedOn = createdOn;
    }


    public string Id { get; private set; } = string.Empty;
    public long? RoomId { get; private set; } // null for private conversation
    public List<long> Participants { get; private set; } // empty for room conversation. userid for user to user chat
    public bool IsGroup { get; private set; }
    /// <summary>"{lowerId}:{higherId}" for a direct conversation, null for a room. A unique index on it keeps one conversation per pair.</summary>
    public string? DirectKey { get; private set; }
    public DateTime CreatedOn { get; private set; }
    public DateTime UpdatedOn { get; private set; }

    public static Conversation Create(long? roomId, List<long> participants, bool isGroup, DateTime createdOn)
    {
        if (isGroup)
        {
            if (roomId == null || participants.Count != 0)
            {
                throw new ArgumentException(ConversationErrors.InvalidGroupConversation.description);
            }
        }
        else
        {
            if (roomId != null || participants.Count != 2 || participants[0] == participants[1])
            {
                throw new ArgumentException(ConversationErrors.InvalidDirectConversation.description);
            }

            // Sorted, so the pair of users identifies the conversation whichever of them starts it.
            participants = [.. participants.Order()];
        }

        var conversation = new Conversation(roomId, participants, isGroup, createdOn);

        return conversation;
    }

    public static Conversation CreateForRoom(long roomId, DateTime createdOn) =>
        Create(roomId, [], isGroup: true, createdOn);

    public static Conversation CreateDirect(long firstUserId, long secondUserId, DateTime createdOn) =>
        Create(null, [firstUserId, secondUserId], isGroup: false, createdOn);

    public static string DirectKeyFor(long firstUserId, long secondUserId) =>
        string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"{Math.Min(firstUserId, secondUserId)}:{Math.Max(firstUserId, secondUserId)}");

    public bool HasParticipant(long userId) => Participants.Contains(userId);

    public long OtherParticipant(long userId) => IsGroup || !HasParticipant(userId)
        ? throw new InvalidOperationException("Only a participant of a direct conversation has another participant.")
        : Participants.Find(participant => participant != userId);

    public void MarkActivity(DateTime occurredOn)
    {
        if (occurredOn > UpdatedOn)
        {
            UpdatedOn = occurredOn;
        }
    }
}
