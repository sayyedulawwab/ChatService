namespace ChatService.API.Controllers.Rooms;

/// <param name="Password">Null or blank for a public room.</param>
public record CreateRoomRequest(string Name, string? Password);
