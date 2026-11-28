using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.GetDirectConversations;

public record GetDirectConversationsQuery(long userId) : IQuery<List<DirectConversationResponse>>;
