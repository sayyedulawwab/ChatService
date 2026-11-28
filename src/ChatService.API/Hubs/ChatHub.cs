using System.Globalization;
using System.Security.Claims;
using ChatService.API.Extensions;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Application.Conversations.SendDirectMessage;
using ChatService.Application.Conversations.SendRoomMessage;
using ChatService.Application.Rooms.CheckMembership;
using ChatService.Application.Rooms.GetMemberRoomIds;
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Hubs;

/// <summary>
/// Real-time chat. Authenticated by the JWT handler from the access token cookie, which the browser
/// sends on the negotiate request and the WebSocket handshake; the caller's identity always comes from the token.
/// </summary>
[Authorize]
public sealed class ChatHub(PresenceTracker presence, IServiceProvider services) : Hub<IChatClient>
{
    public const string Path = "/chat";

    private Guid UserId => Context.User!.GetUserId();

    private string Username => Context.User!.FindFirstValue(ClaimTypes.Name) ?? "Someone";

    public override async Task OnConnectedAsync()
    {
        Guid userId = UserId;

        // Track the connection before loading rooms: a REST join landing in between then reaches
        // this connection through the tracker, and adding it to a group twice is harmless.
        bool cameOnline = presence.Connected(userId, Context.ConnectionId);

        // Receive events for every room the user belongs to, not only the open one (unread badges).
        IReadOnlyList<Guid> roomIds = await QueryAsync<GetMemberRoomIdsQuery, IReadOnlyList<Guid>>(new GetMemberRoomIdsQuery(userId));

        foreach (Guid roomId in roomIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroups.For(roomId));
        }

        if (cameOnline)
        {
            await Clients.All.UserOnline(userId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Guid userId = UserId;

        if (presence.Disconnected(userId, Context.ConnectionId))
        {
            await Clients.All.UserOffline(userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public IReadOnlyList<Guid> GetOnlineUsers() => presence.OnlineUsers();

    public async Task SubscribeToRoom(Guid roomId)
    {
        await QueryAsync<CheckMembershipQuery, bool>(new CheckMembershipQuery(roomId, UserId));
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroups.For(roomId));
    }

    public async Task UnsubscribeFromRoom(Guid roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomGroups.For(roomId));
    }

    public async Task<MessageResponse> SendRoomMessage(Guid roomId, string content)
    {
        MessageResponse message = await CommandAsync<SendRoomMessageCommand, MessageResponse>(
            new SendRoomMessageCommand(roomId, UserId, content ?? string.Empty));

        await Clients.Group(RoomGroups.For(roomId)).ReceiveMessage(message);

        return message;
    }

    public async Task<MessageResponse> SendDirectMessage(Guid recipientId, string content)
    {
        Guid senderId = UserId;

        MessageResponse message = await CommandAsync<SendDirectMessageCommand, MessageResponse>(
            new SendDirectMessageCommand(senderId, recipientId, content ?? string.Empty));

        // Both users, all their connections: the sender's other tabs see the message too.
        await Clients.Users(ToUserKey(senderId), ToUserKey(recipientId)).ReceiveDirectMessage(message, recipientId);

        return message;
    }

    public async Task Typing(Guid roomId)
    {
        Guid userId = UserId;

        await QueryAsync<CheckMembershipQuery, bool>(new CheckMembershipQuery(roomId, userId));
        await Clients.OthersInGroup(RoomGroups.For(roomId)).UserTyping(roomId, userId, Username);
    }

    public async Task TypingDirect(Guid recipientId)
    {
        if (recipientId == UserId)
        {
            return;
        }

        await Clients.User(ToUserKey(recipientId)).UserTypingDirect(UserId, Username);
    }

    // SignalR's default user id is the NameIdentifier claim, as text.
    private static string ToUserKey(Guid userId) => userId.ToString("D", CultureInfo.InvariantCulture);

    private async Task<TResponse> QueryAsync<TQuery, TResponse>(TQuery query)
        where TQuery : IQuery<TResponse>
    {
        IQueryHandler<TQuery, TResponse> handler = services.GetRequiredService<IQueryHandler<TQuery, TResponse>>();

        return Unwrap(await handler.HandleAsync(query, Context.ConnectionAborted));
    }

    private async Task<TResponse> CommandAsync<TCommand, TResponse>(TCommand command)
        where TCommand : ICommand<TResponse>
    {
        ICommandHandler<TCommand, TResponse> handler = services.GetRequiredService<ICommandHandler<TCommand, TResponse>>();

        return Unwrap(await handler.HandleAsync(command, Context.ConnectionAborted));
    }

    // A HubException's message reaches the client (other exceptions are hidden), so the
    // caller's invoke promise rejects with a readable reason.
    private static T Unwrap<T>(Result<T> result) => result.IsSuccess
        ? result.Value
        : throw new HubException(result.Error.ToHubMessage());
}
