using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.GetDirectMessages;

public record GetDirectMessagesQuery(Guid UserId, Guid OtherUserId, int Page, int PageSize) : IQuery<MessagePageResponse>;
