namespace ChatService.Application.Conversations;

public sealed class MessageResponse
{
    public Guid Id { get; init; }
    public Guid ConversationId { get; init; }

    /// <summary>Null for a direct message.</summary>
    public Guid? RoomId { get; init; }

    public Guid SenderId { get; init; }
    public required string SenderName { get; init; }
    public required string Content { get; init; }
    public DateTime CreatedOnUtc { get; init; }
}
