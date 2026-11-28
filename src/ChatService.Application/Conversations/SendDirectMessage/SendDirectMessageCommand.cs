using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.SendDirectMessage;

public record SendDirectMessageCommand(long senderId, long recipientId, string content) : ICommand<MessageResponse>;
