using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.LeaveRoom;

public record LeaveRoomCommand(Guid RoomId, Guid UserId) : ICommand;
