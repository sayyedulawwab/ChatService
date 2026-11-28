using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Conversations.SendRoomMessage;

internal sealed class SendRoomMessageCommandHandler : ICommandHandler<SendRoomMessageCommand, MessageResponse>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SendRoomMessageCommandHandler(
        IRoomRepository roomRepository,
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        IUserRepository userRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _roomRepository = roomRepository;
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _userRepository = userRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<MessageResponse>> Handle(SendRoomMessageCommand request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetById(request.roomId);

        if (room is null)
        {
            return Result.Failure<MessageResponse>(RoomErrors.NotFound);
        }

        if (!await _roomRepository.IsMember(request.roomId, request.senderId))
        {
            return Result.Failure<MessageResponse>(RoomErrors.NotMember);
        }

        var sender = await _userRepository.GetById(request.senderId);

        if (sender is null)
        {
            return Result.Failure<MessageResponse>(UserErrors.NotFound);
        }

        var now = _dateTimeProvider.UtcNow;

        // Normally created with the room; this also heals a room whose conversation insert failed.
        var conversation = await _conversationRepository.GetByRoomId(room.Id)
            ?? await _conversationRepository.AddRoomConversationIfMissing(Conversation.CreateForRoom(room.Id, now));

        var message = Message.Create(conversation.Id, sender.Id, sender.Name, request.content.Trim(), now);

        await _messageRepository.AddAsync(message);

        conversation.MarkActivity(now);
        await _conversationRepository.UpdateAsync(conversation.Id, conversation);

        return MessagePaging.ToResponse(message, room.Id);
    }
}
