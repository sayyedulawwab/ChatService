namespace ChatService.Application.Conversations;

public sealed class DirectConversationResponse
{
    public required string ConversationId { get; init; }
    public long UserId { get; init; }
    public required string UserName { get; init; }
    public MessageResponse? LastMessage { get; init; }
    public DateTime UpdatedOn { get; init; }
}
