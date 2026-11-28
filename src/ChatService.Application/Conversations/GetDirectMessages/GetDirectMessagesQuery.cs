using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.GetDirectMessages;

public record GetDirectMessagesQuery(long userId, long otherUserId, int page, int pageSize) : IQuery<MessagePageResponse>;
