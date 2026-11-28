using System.Security.Cryptography;
using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.CreateRoom;

internal sealed class CreateRoomCommandHandler : ICommandHandler<CreateRoomCommand, RoomSummaryResponse>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IPasswordHasher _passwordHasher;

    public CreateRoomCommandHandler(
        IRoomRepository roomRepository,
        IConversationRepository conversationRepository,
        IDateTimeProvider dateTimeProvider,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher)
    {
        _roomRepository = roomRepository;
        _conversationRepository = conversationRepository;
        _dateTimeProvider = dateTimeProvider;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<RoomSummaryResponse>> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        var now = _dateTimeProvider.UtcNow;

        string? passwordHash = string.IsNullOrWhiteSpace(request.password)
            ? null
            : _passwordHasher.Hash(request.password, _passwordHasher.GenerateSalt());

        var room = Room.Create(request.name, passwordHash, NewInviteCode(), now);

        room.AddMember(request.userId, Role.Admin, now);

        _roomRepository.Add(room);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The room and its conversation live in different stores, so this is a second write. The room
        // is already committed, so a failure here is logged, not returned: the first message creates it.
        await _conversationRepository.TryAddRoomConversation(Conversation.CreateForRoom(room.Id, now));

        return room.ToSummary(request.userId);
    }

    // 64 random bits, URL-safe. Unique index on the column catches the (very unlikely) collision.
    private static string NewInviteCode() =>
        Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
}
