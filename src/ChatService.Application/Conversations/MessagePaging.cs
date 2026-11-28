using ChatService.Domain.Conversations;

namespace ChatService.Application.Conversations;

internal static class MessagePaging
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    // Caps the skip (MaxPage * MaxPageSize = 1,000,000 messages) so a huge page number can't
    // overflow the offset or make Mongo walk the whole collection. The query validators enforce it.
    public const int MaxPage = 10_000;

    /// <summary>Page 1 is the newest <paramref name="pageSize"/> messages, page 2 the ones before them.</summary>
    public static async Task<MessagePageResponse> LoadPageAsync(
        IMessageRepository messageRepository,
        Conversation conversation,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        // One extra message tells whether an older page exists.
        IReadOnlyList<Message> newestFirst = await messageRepository.GetLatestAsync(
            conversation.Id,
            (page - 1) * pageSize,
            pageSize + 1,
            cancellationToken);

        bool hasMore = newestFirst.Count > pageSize;

        List<MessageResponse> messages = [.. newestFirst
            .Take(pageSize)
            .Reverse()
            .Select(message => ToResponse(message, conversation))];

        return new MessagePageResponse { Messages = messages, HasMore = hasMore };
    }

    public static MessageResponse ToResponse(Message message, Conversation conversation) => new()
    {
        Id = message.Id.Value,
        ConversationId = message.ConversationId.Value,
        RoomId = conversation.RoomId?.Value,
        SenderId = message.SenderId.Value,
        SenderName = message.SenderName.Value,
        Content = message.Content.Value,
        CreatedOnUtc = message.CreatedOnUtc
    };
}
