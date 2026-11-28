using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.JoinRoom;

/// <param name="Password">Required for a private room, ignored for a public one.</param>
public record JoinRoomCommand(Guid RoomId, Guid UserId, string? Password) : ICommand<JoinRoomResponse>;
