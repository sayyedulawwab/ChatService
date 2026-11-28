using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms.JoinRoom;

internal sealed class JoinRoomCommandHandler : ICommandHandler<JoinRoomCommand, JoinRoomResponse>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPasswordHasher _passwordHasher;

    public JoinRoomCommandHandler(
        IRoomRepository roomRepository,
        IUserRepository userRepository,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _roomRepository = roomRepository;
        _userRepository = userRepository;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<JoinRoomResponse>> Handle(JoinRoomCommand request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByIdWithMembers(request.roomId);

        if (room is null)
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.NotFound);
        }

        if (room.IsMember(request.userId))
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.MemberAlreadyExists);
        }

        if (room.PasswordHash is not null
            && (string.IsNullOrEmpty(request.password) || !_passwordHasher.Verify(request.password, room.PasswordHash)))
        {
            return Result.Failure<JoinRoomResponse>(RoomErrors.InvalidPassword);
        }

        return await RoomJoining.AddMember(room, request.userId, _userRepository, _unitOfWork, _dateTimeProvider, cancellationToken);
    }
}
