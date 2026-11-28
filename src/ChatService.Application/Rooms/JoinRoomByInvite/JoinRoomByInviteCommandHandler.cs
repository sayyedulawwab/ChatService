using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

internal sealed class JoinRoomByInviteCommandHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : ICommandHandler<JoinRoomByInviteCommand, JoinRoomResponse>
{
    public async Task<Result<JoinRoomResponse>> HandleAsync(JoinRoomByInviteCommand request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        Room? room = await dbContext.Rooms
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.InviteCode == request.InviteCode, cancellationToken);

        if (room is null)
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.InviteNotFound);
        }

        // Opening an invite link twice is not an error.
        if (room.IsMember(userId))
        {
            return new JoinRoomResponse { Room = RoomResponses.Summary(room, userId), NewMember = null };
        }

        // The invite code stands in for the password, so a private room needs no password here.
        Result<JoinRoomResponse> joined = await RoomJoining.AddMemberAsync(dbContext, room, userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        // Lost a race with another join of the same user (the link opened in two tabs): still not an error.
        if (joined.IsFailure && joined.Error == RoomErrors.MemberAlreadyExists)
        {
            return new JoinRoomResponse { Room = RoomResponses.Summary(room, userId), NewMember = null };
        }

        return joined;
    }
}
