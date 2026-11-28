namespace ChatService.Application.Conversations;

public sealed class DirectConversationResponse
{
    public Guid ConversationId { get; init; }
    public Guid UserId { get; init; }
    public required string UserName { get; init; }
    public MessageResponse? LastMessage { get; init; }
    public DateTime UpdatedOnUtc { get; init; }
}
