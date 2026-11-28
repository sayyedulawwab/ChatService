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
/// Real-time chat. Authenticated by the JWT bearer handler (the token arrives as the
/// <c>access_token</c> query parameter), and the caller's identity always comes from the token.
/// </summary>
[Authorize]
public sealed class ChatHub : Hub<IChatClient>
{
    private readonly PresenceTracker _presence;
    private readonly IServiceProvider _services;

    public ChatHub(PresenceTracker presence, IServiceProvider services)
    {
        _presence = presence;
        _services = services;
    }

    private long UserId => Context.User!.GetUserId();

    private string Username => Context.User!.FindFirstValue(ClaimTypes.Name) ?? $"User {UserId}";

    public override async Task OnConnectedAsync()
    {
        var userId = UserId;

        // Track the connection before loading rooms: a REST join landing in between then reaches
        // this connection through the tracker, and adding it to a group twice is harmless.
        var cameOnline = _presence.Connected(userId, Context.ConnectionId);

        // Receive events for every room the user belongs to, not only the open one (unread badges).
        var roomIds = await Handle<GetMemberRoomIdsQuery, List<long>>(new GetMemberRoomIdsQuery(userId));
        foreach (var roomId in roomIds)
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
        var userId = UserId;

        if (_presence.Disconnected(userId, Context.ConnectionId))
        {
            await Clients.All.UserOffline(userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public IReadOnlyList<long> GetOnlineUsers() => _presence.OnlineUsers();

    public async Task SubscribeToRoom(long roomId)
    {
        await Handle<CheckMembershipQuery, bool>(new CheckMembershipQuery(roomId, UserId));
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroups.For(roomId));
    }

    public async Task UnsubscribeFromRoom(long roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomGroups.For(roomId));
    }

    public async Task<MessageResponse> SendRoomMessage(long roomId, string content)
    {
        var message = await HandleCommand<SendRoomMessageCommand, MessageResponse>(
            new SendRoomMessageCommand(roomId, UserId, content ?? string.Empty));

        await Clients.Group(RoomGroups.For(roomId)).ReceiveMessage(message);

        return message;
    }

    public async Task<MessageResponse> SendDirectMessage(long recipientId, string content)
    {
        var senderId = UserId;

        var message = await HandleCommand<SendDirectMessageCommand, MessageResponse>(
            new SendDirectMessageCommand(senderId, recipientId, content ?? string.Empty));

        // Both users, all their connections: the sender's other tabs see the message too.
        await Clients.Users(
                senderId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                recipientId.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .ReceiveDirectMessage(message, recipientId);

        return message;
    }

    public async Task Typing(long roomId)
    {
        var userId = UserId;

        await Handle<CheckMembershipQuery, bool>(new CheckMembershipQuery(roomId, userId));
        await Clients.OthersInGroup(RoomGroups.For(roomId)).UserTyping(roomId, userId, Username);
    }

    public async Task TypingDirect(long recipientId)
    {
        if (recipientId == UserId)
        {
            return;
        }

        await Clients.User(recipientId.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .UserTypingDirect(UserId, Username);
    }

    private async Task<TResponse> Handle<TQuery, TResponse>(TQuery query)
        where TQuery : IQuery<TResponse>
    {
        var handler = _services.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
        return Unwrap(await handler.Handle(query, Context.ConnectionAborted));
    }

    private async Task<TResponse> HandleCommand<TCommand, TResponse>(TCommand command)
        where TCommand : ICommand<TResponse>
    {
        var handler = _services.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
        return Unwrap(await handler.Handle(command, Context.ConnectionAborted));
    }

    // A HubException's message reaches the client (other exceptions are hidden), so the
    // caller's invoke promise rejects with a readable reason.
    private static T Unwrap<T>(Result<T> result) => result.IsSuccess
        ? result.Value
        : throw new HubException(result.Error.ToHubMessage());
}
