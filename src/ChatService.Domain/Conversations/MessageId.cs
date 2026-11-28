namespace ChatService.Domain.Conversations;

public record MessageId(Guid Value)
{
    public static MessageId New() => new(Guid.CreateVersion7());
}
