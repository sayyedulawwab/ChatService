namespace ChatService.Application.Conversations;

public sealed class MessagePageResponse
{
    public static MessagePageResponse Empty { get; } = new() { Messages = [], HasMore = false };

    /// <summary>Oldest first within the page.</summary>
    public required List<MessageResponse> Messages { get; init; }
    public bool HasMore { get; init; }
}
