using ChatService.Application.Conversations;
using ChatService.Application.Rooms;

namespace ChatService.API.Hubs;

/// <summary>Events the server sends to connected clients. Method names are the event names.</summary>
public interface IChatClient
{
    Task ReceiveMessage(MessageResponse message);
    Task ReceiveDirectMessage(MessageResponse message, long recipientId);
    Task UserTyping(long roomId, long userId, string username);
    Task UserTypingDirect(long userId, string username);
    Task UserJoinedRoom(long roomId, MemberResponse member);
    Task UserLeftRoom(long roomId, long userId);
    Task UserOnline(long userId);
    Task UserOffline(long userId);
}
