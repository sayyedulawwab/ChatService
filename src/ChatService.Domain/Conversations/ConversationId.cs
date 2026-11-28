namespace ChatService.Domain.Conversations;

public record ConversationId(Guid Value)
{
    public static ConversationId New() => new(Guid.CreateVersion7());
}
