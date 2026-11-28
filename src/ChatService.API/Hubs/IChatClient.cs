using ChatService.Application.Conversations;
using ChatService.Application.Rooms;

namespace ChatService.API.Hubs;

/// <summary>Events the server sends to connected clients. Method names are the event names.</summary>
public interface IChatClient
{
    Task ReceiveMessage(MessageResponse message);
    Task ReceiveDirectMessage(MessageResponse message, Guid recipientId);
    Task UserTyping(Guid roomId, Guid userId, string username);
    Task UserTypingDirect(Guid userId, string username);
    Task UserJoinedRoom(Guid roomId, MemberResponse member);
    Task UserLeftRoom(Guid roomId, Guid userId);
    Task UserOnline(Guid userId);
    Task UserOffline(Guid userId);
}
