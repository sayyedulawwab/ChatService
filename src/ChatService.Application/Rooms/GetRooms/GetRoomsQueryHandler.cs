using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.GetRooms;

internal sealed class GetRoomsQueryHandler : IQueryHandler<GetRoomsQuery, List<RoomSummaryResponse>>
{
    private readonly IRoomRepository _roomRepository;

    public GetRoomsQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<Result<List<RoomSummaryResponse>>> Handle(GetRoomsQuery request, CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetVisibleTo(request.userId);

        return rooms
            .Select(room => room.ToSummary(request.userId))
            .OrderBy(room => room.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
