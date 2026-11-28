using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.GetMemberRoomIds;

internal sealed class GetMemberRoomIdsQueryHandler : IQueryHandler<GetMemberRoomIdsQuery, List<long>>
{
    private readonly IRoomRepository _roomRepository;

    public GetMemberRoomIdsQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<Result<List<long>>> Handle(GetMemberRoomIdsQuery request, CancellationToken cancellationToken) =>
        await _roomRepository.GetRoomIdsForMember(request.userId);
}
