using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

public record JoinRoomByInviteCommand(string inviteCode, long userId) : ICommand<JoinRoomResponse>;
