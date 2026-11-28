using System.Text.Json.Serialization;

namespace ChatService.API.Controllers.Rooms;

public record JoinRoomRequest([property: JsonRequired] long roomId);
