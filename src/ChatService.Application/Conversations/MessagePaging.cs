using ChatService.Domain.Conversations;

namespace ChatService.Application.Conversations;

internal static class MessagePaging
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;
    public const int MaxContentLength = 4000;
    // Caps the skip (MaxPage * MaxPageSize = 1,000,000 messages) so a huge page number can't
    // overflow the offset or make Mongo walk the whole collection.
    public const int MaxPage = 10_000;

    /// <summary>
    /// Page 1 is the newest <paramref name="pageSize"/> messages, page 2 the ones before them.
    /// Out-of-range values are clamped rather than rejected.
    /// </summary>
    public static async Task<MessagePageResponse> LoadPage(
        IMessageRepository messageRepository,
        Conversation conversation,
        int page,
        int pageSize)
    {
        if (page > MaxPage)
        {
            return MessagePageResponse.Empty;
        }

        page = Math.Max(page, 1);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        // One extra message tells whether an older page exists.
        var newestFirst = await messageRepository.GetLatestByConversationIdAsync(
            conversation.Id,
            (page - 1) * pageSize,
            pageSize + 1);

        var hasMore = newestFirst.Count > pageSize;

        var messages = newestFirst
            .Take(pageSize)
            .Reverse()
            .Select(message => ToResponse(message, conversation.RoomId))
            .ToList();

        return new MessagePageResponse { Messages = messages, HasMore = hasMore };
    }

    public static MessageResponse ToResponse(Message message, long? roomId) => new()
    {
        Id = message.Id,
        ConversationId = message.ConversationId,
        RoomId = roomId,
        SenderId = message.SenderId,
        SenderName = message.SenderName,
        Content = message.Content,
        CreatedOn = message.CreatedOn
    };
}
