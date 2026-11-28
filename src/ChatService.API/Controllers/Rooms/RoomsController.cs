using Asp.Versioning;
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
using ChatService.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Controllers.Rooms;

[Route("api/v{v:apiVersion}/rooms")]
[ApiController]
[Authorize]
public class RoomsController(IHubContext<ChatHub, IChatClient> hub, PresenceTracker presence) : ControllerBase
{
    [MapToApiVersion(1)]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomSummaryResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRooms(
        IQueryHandler<GetRoomsQuery, IReadOnlyList<RoomSummaryResponse>> handler,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<RoomSummaryResponse>> result = await handler.HandleAsync(new GetRoomsQuery(User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    [MapToApiVersion(1)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<RoomDetailsResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoom(
        Guid id,
        IQueryHandler<GetRoomQuery, RoomDetailsResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<RoomDetailsResponse> result = await handler.HandleAsync(new GetRoomQuery(id, User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    [MapToApiVersion(1)]
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRoom(
        CreateRoomRequest request,
        ICommandHandler<CreateRoomCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        Guid userId = User.GetUserId();

        Result<Guid> result = await handler.HandleAsync(new CreateRoomCommand(request.Name, request.Password, userId), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        // The creator's open tabs start receiving the room's events at once.
        await RoomGroups.SubscribeAsync(hub.Groups, presence, userId, result.Value);

        return Created(string.Empty, new IdResponse(result.Value));
    }

    [MapToApiVersion(1)]
    [HttpPost("{id:guid}/join")]
    [ProducesResponseType<RoomSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> JoinRoom(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JoinRoomRequest? request,
        ICommandHandler<JoinRoomCommand, JoinRoomResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<JoinRoomResponse> result = await handler.HandleAsync(new JoinRoomCommand(id, User.GetUserId(), request?.Password), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(await AnnounceJoinAsync(result.Value));
    }

    [MapToApiVersion(1)]
    [HttpGet("invites/{inviteCode}")]
    [ProducesResponseType<RoomSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoomByInvite(
        string inviteCode,
        IQueryHandler<GetRoomByInviteQuery, RoomSummaryResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<RoomSummaryResponse> result = await handler.HandleAsync(new GetRoomByInviteQuery(inviteCode, User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    [MapToApiVersion(1)]
    [HttpPost("invites/{inviteCode}/join")]
    [ProducesResponseType<RoomSummaryResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> JoinRoomByInvite(
        string inviteCode,
        ICommandHandler<JoinRoomByInviteCommand, JoinRoomResponse> handler,
        CancellationToken cancellationToken)
    {
        Result<JoinRoomResponse> result = await handler.HandleAsync(new JoinRoomByInviteCommand(inviteCode, User.GetUserId()), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(await AnnounceJoinAsync(result.Value));
    }

    [MapToApiVersion(1)]
    [HttpDelete("{id:guid}/membership")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LeaveRoom(
        Guid id,
        ICommandHandler<LeaveRoomCommand> handler,
        CancellationToken cancellationToken)
    {
        Guid userId = User.GetUserId();

        Result result = await handler.HandleAsync(new LeaveRoomCommand(id, userId), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        // Tell the room (and the user's own tabs) before their connections leave the group.
        await hub.Clients.Group(RoomGroups.For(id)).UserLeftRoom(id, userId);
        await RoomGroups.UnsubscribeAsync(hub.Groups, presence, userId, id);

        return NoContent();
    }

    /// <summary>Page 1 is the newest messages; each page is oldest first.</summary>
    [MapToApiVersion(1)]
    [HttpGet("{id:guid}/messages")]
    [ProducesResponseType<MessagePageResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRoomMessages(
        Guid id,
        IQueryHandler<GetRoomMessagesQuery, MessagePageResponse> handler,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        Result<MessagePageResponse> result = await handler.HandleAsync(new GetRoomMessagesQuery(id, User.GetUserId(), page, pageSize), cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToActionResult();
        }

        return Ok(result.Value);
    }

    private async Task<RoomSummaryResponse> AnnounceJoinAsync(JoinRoomResponse joined)
    {
        if (joined.NewMember is not null)
        {
            Guid roomId = joined.Room.Id;

            await RoomGroups.SubscribeAsync(hub.Groups, presence, joined.NewMember.UserId, roomId);
            await hub.Clients.Group(RoomGroups.For(roomId)).UserJoinedRoom(roomId, joined.NewMember);
        }

        return joined.Room;
    }
}
