namespace ChatService.Application.Conversations;

public sealed class MessageResponse
{
    public required string Id { get; init; }
    public required string ConversationId { get; init; }
    public long? RoomId { get; init; }
    public long SenderId { get; init; }
    public required string SenderName { get; init; }
    public required string Content { get; init; }
    public DateTime CreatedOn { get; init; }
}
