using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetRoomByInvite;

public record GetRoomByInviteQuery(string inviteCode, long userId) : IQuery<RoomSummaryResponse>;
