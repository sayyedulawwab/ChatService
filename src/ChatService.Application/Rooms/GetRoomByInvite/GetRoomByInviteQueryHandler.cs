using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.GetRoomByInvite;

internal sealed class GetRoomByInviteQueryHandler : IQueryHandler<GetRoomByInviteQuery, RoomSummaryResponse>
{
    private readonly IRoomRepository _roomRepository;

    public GetRoomByInviteQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<Result<RoomSummaryResponse>> Handle(GetRoomByInviteQuery request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByInviteCodeWithMembers(request.inviteCode);

        if (room is null)
        {
            return Result.Failure<RoomSummaryResponse>(RoomErrors.InviteNotFound);
        }

        return room.ToSummary(request.userId);
    }
}
