using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.JoinRoom;

internal sealed class JoinRoomCommandHandler(
    IApplicationDbContext dbContext,
    IAuthService authService,
    TimeProvider timeProvider)
    : ICommandHandler<JoinRoomCommand, JoinRoomResponse>
{
    public async Task<Result<JoinRoomResponse>> HandleAsync(JoinRoomCommand request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        Room? room = await dbContext.Rooms
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.Id == new RoomId(request.RoomId), cancellationToken);

        if (room is null)
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.NotFound);
        }

        if (room.IsMember(userId))
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.MemberAlreadyExists);
        }

        if (room.PasswordHash is not null
            && (string.IsNullOrEmpty(request.Password) || !authService.VerifyPassword(request.Password, room.PasswordHash)))
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.InvalidPassword);
        }

        return await RoomJoining.AddMemberAsync(dbContext, room, userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
    }
}
