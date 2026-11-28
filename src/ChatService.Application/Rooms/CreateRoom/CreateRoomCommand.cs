using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.CreateRoom;

/// <param name="Password">Null or blank creates a public room.</param>
public record CreateRoomCommand(string Name, string? Password, Guid UserId) : ICommand<Guid>;
