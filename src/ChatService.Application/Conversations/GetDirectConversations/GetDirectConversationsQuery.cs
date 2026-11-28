using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.GetDirectConversations;

public record GetDirectConversationsQuery(Guid UserId) : IQuery<IReadOnlyList<DirectConversationResponse>>;
