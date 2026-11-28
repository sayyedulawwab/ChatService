using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.GetRoom;

internal sealed class GetRoomQueryHandler : IQueryHandler<GetRoomQuery, RoomDetailsResponse>
{
    private readonly IRoomRepository _roomRepository;
    public GetRoomQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<Result<RoomDetailsResponse>> Handle(GetRoomQuery request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByIdWithMembers(request.roomId);

        if (room is null)
        {
            return Result.Failure<RoomDetailsResponse>(RoomErrors.NotFound);
        }

        var isMember = room.IsMember(request.userId);

        if (room.IsPrivate && !isMember)
        {
            return Result.Failure<RoomDetailsResponse>(RoomErrors.NotMember);
        }

        var roomResponse = new RoomDetailsResponse()
        {
            Id = room.Id,
            Name = room.Name,
            IsPrivate = room.IsPrivate,
            IsMember = isMember,
            InviteCode = isMember ? room.InviteCode : null,
            CreatedOn = room.CreatedOn,
            Members = isMember
                ? room.Members
                    .OrderBy(member => member.JoinedOn)
                    .Select(member => member.ToResponse(member.User))
                    .ToList()
                : []
        };

        return roomResponse;
    }
}
