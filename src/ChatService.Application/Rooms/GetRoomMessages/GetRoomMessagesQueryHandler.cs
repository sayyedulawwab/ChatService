using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;

namespace ChatService.Application.Rooms.GetRoomMessages;

internal sealed class GetRoomMessagesQueryHandler : IQueryHandler<GetRoomMessagesQuery, MessagePageResponse>
{
    private readonly IRoomRepository _roomRepository;
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;

    public GetRoomMessagesQueryHandler(
        IRoomRepository roomRepository,
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository)
    {
        _roomRepository = roomRepository;
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
    }

    public async Task<Result<MessagePageResponse>> Handle(GetRoomMessagesQuery request, CancellationToken cancellationToken)
    {
        if (await _roomRepository.GetById(request.roomId) is null)
        {
            return Result.Failure<MessagePageResponse>(RoomErrors.NotFound);
        }

        if (!await _roomRepository.IsMember(request.roomId, request.userId))
        {
            return Result.Failure<MessagePageResponse>(RoomErrors.NotMember);
        }

        var conversation = await _conversationRepository.GetByRoomId(request.roomId);

        if (conversation is null)
        {
            return MessagePageResponse.Empty;
        }

        return await MessagePaging.LoadPage(_messageRepository, conversation, request.page, request.pageSize);
    }
}
