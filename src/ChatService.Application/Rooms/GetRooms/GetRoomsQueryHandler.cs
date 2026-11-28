using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.GetRooms;

internal sealed class GetRoomsQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetRoomsQuery, IReadOnlyList<RoomSummaryResponse>>
{
    public async Task<Result<IReadOnlyList<RoomSummaryResponse>>> HandleAsync(GetRoomsQuery request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        List<Room> rooms = await dbContext.Rooms
            .AsNoTracking()
            .Include(room => room.Members)
            .Where(room => room.PasswordHash == null || room.Members.Any(member => member.UserId == userId))
            .OrderBy(room => room.Name)
            .ThenBy(room => room.Id)
            .ToListAsync(cancellationToken);

        return rooms.ConvertAll(room => RoomResponses.Summary(room, userId));
    }
}
