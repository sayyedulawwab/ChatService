using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.LeaveRoom;

public record LeaveRoomCommand(long roomId, long userId) : ICommand;
