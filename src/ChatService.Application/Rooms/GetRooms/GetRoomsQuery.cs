using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetRooms;

/// <summary>Public rooms plus the private rooms the user is a member of.</summary>
public record GetRoomsQuery(Guid UserId) : IQuery<IReadOnlyList<RoomSummaryResponse>>;
