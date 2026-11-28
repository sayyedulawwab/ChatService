using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.SendRoomMessage;

public record SendRoomMessageCommand(long roomId, long senderId, string content) : ICommand<MessageResponse>;
