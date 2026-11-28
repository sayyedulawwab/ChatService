using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Conversations.SendRoomMessage;

public record SendRoomMessageCommand(Guid RoomId, Guid SenderId, string Content) : ICommand<MessageResponse>;
