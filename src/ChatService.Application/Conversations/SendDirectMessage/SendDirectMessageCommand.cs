using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.SendDirectMessage;

public record SendDirectMessageCommand(Guid SenderId, Guid RecipientId, string Content) : ICommand<MessageResponse>;
