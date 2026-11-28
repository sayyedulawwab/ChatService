using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.LeaveRoom;

internal sealed class LeaveRoomCommandHandler(IApplicationDbContext dbContext)
    : ICommandHandler<LeaveRoomCommand>
{
    public async Task<Result> HandleAsync(LeaveRoomCommand request, CancellationToken cancellationToken)
    {
        Room? room = await dbContext.Rooms
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.Id == new RoomId(request.RoomId), cancellationToken);

        if (room is null)
        {
            return Result.Failure(RoomErrors.NotFound);
        }

        Result removed = room.RemoveMember(new UserId(request.UserId));

        if (removed.IsFailure)
        {
            return removed;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            // A concurrent leave already deleted the membership.
            return Result.Failure(RoomErrors.NotMember);
        }

        return Result.Success();
    }
}
