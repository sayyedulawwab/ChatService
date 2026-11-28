namespace ChatService.Application.Conversations;

public class ConversationResponse
{
    public long? RoomId { get; init; }
    public required List<long> Participants { get; init; }
    public required List<MessageResponse> Messages { get; init; }
}

public class MessageResponse
{
    public required string SenderName { get; init; }
    public required string Content { get; init; }
    public DateTime CreatedOn { get; init; }
}
