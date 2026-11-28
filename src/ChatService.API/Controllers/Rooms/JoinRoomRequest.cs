namespace ChatService.API.Controllers.Rooms;

/// <param name="Password">Required for a private room, ignored for a public one. The whole body may be omitted.</param>
public record JoinRoomRequest(string? Password);
