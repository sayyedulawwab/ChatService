using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.CheckMembership;

internal sealed class CheckMembershipQueryHandler : IQueryHandler<CheckMembershipQuery, bool>
{
    private readonly IRoomRepository _roomRepository;

    public CheckMembershipQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<Result<bool>> Handle(CheckMembershipQuery request, CancellationToken cancellationToken)
    {
        if (await _roomRepository.IsMember(request.roomId, request.userId))
        {
            return true;
        }

        return await _roomRepository.GetById(request.roomId) is null
            ? Result.Failure<bool>(RoomErrors.NotFound)
            : Result.Failure<bool>(RoomErrors.NotMember);
    }
}
