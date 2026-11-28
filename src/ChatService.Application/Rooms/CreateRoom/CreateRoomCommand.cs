using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.CreateRoom;

/// <param name="password">Null or blank creates a public room.</param>
public record CreateRoomCommand(string name, string? password, long userId) : ICommand<RoomSummaryResponse>;
