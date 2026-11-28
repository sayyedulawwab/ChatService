using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.GetRoomMessages;

internal sealed class GetRoomMessagesQueryHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository)
    : IQueryHandler<GetRoomMessagesQuery, MessagePageResponse>
{
    public async Task<Result<MessagePageResponse>> HandleAsync(GetRoomMessagesQuery request, CancellationToken cancellationToken)
    {
        Result membership = await RoomAccess.CheckMemberAsync(dbContext, new RoomId(request.RoomId), new UserId(request.UserId), cancellationToken);

        if (membership.IsFailure)
        {
            return Result.Failure<MessagePageResponse>(membership.Error);
        }

        Conversation? conversation = await conversationRepository.GetByRoomIdAsync(new RoomId(request.RoomId), cancellationToken);

        if (conversation is null)
        {
            return MessagePageResponse.Empty;
        }

        return await MessagePaging.LoadPageAsync(messageRepository, conversation, request.Page, request.PageSize, cancellationToken);
    }
}
