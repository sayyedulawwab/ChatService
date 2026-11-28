using System.Globalization;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Domain.Conversations;

/// <summary>
/// The message stream of a room (<see cref="RoomId"/> set, no participants) or of two users
/// (no room, exactly two different participants, stored sorted so the pair identifies it).
/// </summary>
public sealed class Conversation : Entity<ConversationId>
{
    private Conversation(ConversationId id, RoomId? roomId, List<UserId> participants, DateTime createdOnUtc) : base(id)
    {
        RoomId = roomId;
        Participants = participants;
        IsGroup = roomId is not null;
        DirectKey = IsGroup ? null : DirectKeyFor(participants[0], participants[1]);
        CreatedOnUtc = createdOnUtc;
        UpdatedOnUtc = createdOnUtc;
    }

    public RoomId? RoomId { get; private set; }
    public List<UserId> Participants { get; private set; }
    public bool IsGroup { get; private set; }

    /// <summary>"{lower id}:{higher id}" for a direct conversation, null for a room. A unique index on it keeps one conversation per pair.</summary>
    public string? DirectKey { get; private set; }

    public DateTime CreatedOnUtc { get; private set; }
    public DateTime UpdatedOnUtc { get; private set; }

    public static Conversation CreateForRoom(RoomId roomId, DateTime createdOnUtc)
    {
        return new Conversation(ConversationId.New(), roomId, [], createdOnUtc);
    }

    public static Result<Conversation> CreateDirect(UserId firstUserId, UserId secondUserId, DateTime createdOnUtc)
    {
        if (firstUserId == secondUserId)
        {
            return Result.Failure<Conversation>(ConversationErrors.CannotMessageYourself);
        }

        // Sorted, so the pair of users identifies the conversation whichever of them starts it.
        List<UserId> participants = [.. new[] { firstUserId, secondUserId }.OrderBy(userId => userId.Value)];

        return new Conversation(ConversationId.New(), roomId: null, participants, createdOnUtc);
    }

    public static string DirectKeyFor(UserId firstUserId, UserId secondUserId)
    {
        (UserId low, UserId high) = firstUserId.Value.CompareTo(secondUserId.Value) <= 0
            ? (firstUserId, secondUserId)
            : (secondUserId, firstUserId);

        return string.Create(CultureInfo.InvariantCulture, $"{low.Value}:{high.Value}");
    }

    public bool HasParticipant(UserId userId) => Participants.Contains(userId);

    public UserId OtherParticipant(UserId userId) => IsGroup || !HasParticipant(userId)
        ? throw new InvalidOperationException("Only a participant of a direct conversation has another participant.")
        : Participants.Find(participant => participant != userId)!;

    public void MarkActivity(DateTime occurredOnUtc)
    {
        if (occurredOnUtc > UpdatedOnUtc)
        {
            UpdatedOnUtc = occurredOnUtc;
        }
    }
}
