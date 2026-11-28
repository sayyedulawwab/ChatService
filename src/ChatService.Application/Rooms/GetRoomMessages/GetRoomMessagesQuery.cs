using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;

namespace ChatService.Application.Rooms.GetRoomMessages;

public record GetRoomMessagesQuery(long roomId, long userId, int page, int pageSize) : IQuery<MessagePageResponse>;
