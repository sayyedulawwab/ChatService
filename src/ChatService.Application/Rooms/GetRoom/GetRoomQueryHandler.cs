using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.GetRoom;

internal sealed class GetRoomQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetRoomQuery, RoomDetailsResponse>
{
    public async Task<Result<RoomDetailsResponse>> HandleAsync(GetRoomQuery request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        Room? room = await dbContext.Rooms
            .AsNoTracking()
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.Id == new RoomId(request.RoomId), cancellationToken);

        if (room is null)
        {
            return Result.Failure<RoomDetailsResponse>(RoomErrors.NotFound);
        }

        bool isMember = room.IsMember(userId);

        if (room.IsPrivate && !isMember)
        {
            return Result.Failure<RoomDetailsResponse>(RoomErrors.NotMember);
        }

        List<MemberResponse> members = [];

        if (isMember)
        {
            List<UserId> memberIds = [.. room.Members.Select(member => member.UserId)];

            Dictionary<Guid, string> namesById = await dbContext.Users
                .AsNoTracking()
                .Where(user => memberIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id.Value, user => user.Name.Value, cancellationToken);

            members = [.. room.Members
                .OrderBy(member => member.JoinedOnUtc)
                .Select(member => RoomResponses.Member(member, namesById.GetValueOrDefault(member.UserId.Value, "Unknown user")))];
        }

        var roomResponse = new RoomDetailsResponse
        {
            Id = room.Id.Value,
            Name = room.Name.Value,
            IsPrivate = room.IsPrivate,
            IsMember = isMember,
            InviteCode = isMember ? room.InviteCode : null,
            CreatedOnUtc = room.CreatedOnUtc,
            Members = members
        };

        return roomResponse;
    }
}
