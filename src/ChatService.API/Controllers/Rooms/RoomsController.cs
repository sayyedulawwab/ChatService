using ChatService.API.Extensions;
using ChatService.API.Hubs;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Application.Rooms;
using ChatService.Application.Rooms.CreateRoom;
using ChatService.Application.Rooms.GetRoom;
using ChatService.Application.Rooms.GetRoomByInvite;
using ChatService.Application.Rooms.GetRoomMessages;
using ChatService.Application.Rooms.GetRooms;
using ChatService.Application.Rooms.JoinRoom;
using ChatService.Application.Rooms.JoinRoomByInvite;
using ChatService.Application.Rooms.LeaveRoom;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Controllers.Rooms;
[Route("api/rooms")]
[ApiController]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly IHubContext<ChatHub, IChatClient> _hub;
    private readonly PresenceTracker _presence;

    public RoomsController(IHubContext<ChatHub, IChatClient> hub, PresenceTracker presence)
    {
        _hub = hub;
        _presence = presence;
    }

    [HttpGet]
    public async Task<IActionResult> List(IQueryHandler<GetRoomsQuery, List<RoomSummaryResponse>> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetRoomsQuery(User.GetUserId()), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, IQueryHandler<GetRoomQuery, RoomDetailsResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetRoomQuery(id, User.GetUserId()), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateRoomRequest request, ICommandHandler<CreateRoomCommand, RoomSummaryResponse> handler, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        var result = await handler.Handle(new CreateRoomCommand(request.name ?? string.Empty, request.password, userId), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        await RoomGroups.Subscribe(_hub.Groups, _presence, userId, result.Value.Id);

        return CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value);
    }

    [HttpPost("{id:long}/join")]
    public async Task<IActionResult> Join(
        long id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] JoinRoomRequest? request,
        ICommandHandler<JoinRoomCommand, JoinRoomResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new JoinRoomCommand(id, User.GetUserId(), request?.password), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(await AnnounceJoin(result.Value));
    }

    [HttpGet("invites/{inviteCode}")]
    public async Task<IActionResult> GetInvite(string inviteCode, IQueryHandler<GetRoomByInviteQuery, RoomSummaryResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new GetRoomByInviteQuery(inviteCode, User.GetUserId()), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }

    [HttpPost("invites/{inviteCode}/join")]
    public async Task<IActionResult> JoinByInvite(string inviteCode, ICommandHandler<JoinRoomByInviteCommand, JoinRoomResponse> handler, CancellationToken cancellationToken)
    {
        var result = await handler.Handle(new JoinRoomByInviteCommand(inviteCode, User.GetUserId()), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(await AnnounceJoin(result.Value));
    }

    [HttpDelete("{id:long}/membership")]
    public async Task<IActionResult> Leave(long id, ICommandHandler<LeaveRoomCommand> handler, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        var result = await handler.Handle(new LeaveRoomCommand(id, userId), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        // Tell the room (and the user's own tabs) before their connections leave the group.
        await _hub.Clients.Group(RoomGroups.For(id)).UserLeftRoom(id, userId);
        await RoomGroups.Unsubscribe(_hub.Groups, _presence, userId, id);

        return NoContent();
    }

    [HttpGet("{id:long}/messages")]
    public async Task<IActionResult> Messages(
        long id,
        IQueryHandler<GetRoomMessagesQuery, MessagePageResponse> handler,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var result = await handler.Handle(new GetRoomMessagesQuery(id, User.GetUserId(), page, pageSize), cancellationToken);

        return result.IsFailure ? result.Error.ToActionResult() : Ok(result.Value);
    }

    private async Task<RoomSummaryResponse> AnnounceJoin(JoinRoomResponse joined)
    {
        if (joined.NewMember is not null)
        {
            var roomId = joined.Room.Id;

            await RoomGroups.Subscribe(_hub.Groups, _presence, joined.NewMember.UserId, roomId);
            await _hub.Clients.Group(RoomGroups.For(roomId)).UserJoinedRoom(roomId, joined.NewMember);
        }

        return joined.Room;
    }
}
