using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.GetMemberRoomIds;

internal sealed class GetMemberRoomIdsQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetMemberRoomIdsQuery, IReadOnlyList<Guid>>
{
    public async Task<Result<IReadOnlyList<Guid>>> HandleAsync(GetMemberRoomIdsQuery request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        List<Guid> roomIds = await dbContext.Rooms
            .AsNoTracking()
            .Where(room => room.Members.Any(member => member.UserId == userId))
            .Select(room => room.Id.Value)
            .ToListAsync(cancellationToken);

        return roomIds;
    }
}
