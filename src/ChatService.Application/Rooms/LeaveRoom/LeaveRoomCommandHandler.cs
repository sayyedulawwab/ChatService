using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.LeaveRoom;

internal sealed class LeaveRoomCommandHandler : ICommandHandler<LeaveRoomCommand>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LeaveRoomCommandHandler(IRoomRepository roomRepository, IUnitOfWork unitOfWork)
    {
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(LeaveRoomCommand request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByIdWithMembers(request.roomId);

        if (room is null)
        {
            return Result.Failure(RoomErrors.NotFound);
        }

        if (!room.IsMember(request.userId))
        {
            return Result.Failure(RoomErrors.NotMember);
        }

        room.RemoveMember(request.userId);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            // A concurrent leave already deleted the membership.
            return Result.Failure(RoomErrors.NotMember);
        }

        return Result.Success();
    }
}
