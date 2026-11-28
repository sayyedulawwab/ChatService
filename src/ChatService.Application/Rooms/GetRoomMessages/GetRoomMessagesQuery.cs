using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;

namespace ChatService.Application.Rooms.GetRoomMessages;

public record GetRoomMessagesQuery(Guid RoomId, Guid UserId, int Page, int PageSize) : IQuery<MessagePageResponse>;
