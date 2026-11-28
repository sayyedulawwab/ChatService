using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetRoomByInvite;

public record GetRoomByInviteQuery(string InviteCode, Guid UserId) : IQuery<RoomSummaryResponse>;
