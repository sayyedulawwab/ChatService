namespace ChatService.API.Controllers.Rooms;

/// <param name="password">Null or blank for a public room.</param>
public record CreateRoomRequest(string? name, string? password);
