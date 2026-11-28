using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetRoom;

public record GetRoomQuery(Guid RoomId, Guid UserId) : IQuery<RoomDetailsResponse>;
