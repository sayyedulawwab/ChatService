using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

internal sealed class JoinRoomByInviteCommandHandler : ICommandHandler<JoinRoomByInviteCommand, JoinRoomResponse>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JoinRoomByInviteCommandHandler(
        IRoomRepository roomRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _roomRepository = roomRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<JoinRoomResponse>> Handle(JoinRoomByInviteCommand request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByInviteCodeWithMembers(request.inviteCode);

        if (room is null)
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.InviteNotFound);
        }

        // Opening an invite link twice is not an error.
        if (room.IsMember(request.userId))
        {
            return new JoinRoomResponse { Room = room.ToSummary(request.userId), NewMember = null };
        }

        // The invite code stands in for the password, so a private room needs no password here.
        var joined = await RoomJoining.AddMember(room, request.userId, _userRepository, _unitOfWork, _dateTimeProvider, cancellationToken);

        // Lost a race with another join of the same user (e.g. the link opened in two tabs): still not an error.
        if (joined.IsFailure && joined.Error == RoomErrors.MemberAlreadyExists)
        {
            return new JoinRoomResponse { Room = room.ToSummary(request.userId), NewMember = null };
        }

        return joined;
    }
}
