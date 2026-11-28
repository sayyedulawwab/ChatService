using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.GetRoomByInvite;

internal sealed class GetRoomByInviteQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetRoomByInviteQuery, RoomSummaryResponse>
{
    public async Task<Result<RoomSummaryResponse>> HandleAsync(GetRoomByInviteQuery request, CancellationToken cancellationToken)
    {
        Room? room = await dbContext.Rooms
            .AsNoTracking()
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.InviteCode == request.InviteCode, cancellationToken);

        if (room is null)
        {
            return Result.Failure<RoomSummaryResponse>(RoomErrors.InviteNotFound);
        }

        return RoomResponses.Summary(room, new UserId(request.UserId));
    }
}
