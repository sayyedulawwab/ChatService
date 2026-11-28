using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

public record JoinRoomByInviteCommand(string InviteCode, Guid UserId) : ICommand<JoinRoomResponse>;
