using ChatService.Application.Abstractions.Data;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms;

// One membership rule for REST reads and every hub method that targets a room.
internal static class RoomAccess
{
    public static async Task<Result> CheckMemberAsync(IApplicationDbContext dbContext, RoomId roomId, UserId userId, CancellationToken cancellationToken)
    {
        bool isMember = await dbContext.Rooms
            .AnyAsync(room => room.Id == roomId && room.Members.Any(member => member.UserId == userId), cancellationToken);

        if (isMember)
        {
            return Result.Success();
        }

        bool roomExists = await dbContext.Rooms.AnyAsync(room => room.Id == roomId, cancellationToken);

        return Result.Failure(roomExists ? RoomErrors.NotMember : RoomErrors.NotFound);
    }
}
