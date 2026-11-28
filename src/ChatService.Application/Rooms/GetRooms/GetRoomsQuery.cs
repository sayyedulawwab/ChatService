using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetRooms;

public record GetRoomsQuery(long userId) : IQuery<List<RoomSummaryResponse>>;
