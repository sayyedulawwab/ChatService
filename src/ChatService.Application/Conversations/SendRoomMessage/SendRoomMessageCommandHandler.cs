using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Conversations.SendRoomMessage;

internal sealed class SendRoomMessageCommandHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository,
    TimeProvider timeProvider)
    : ICommandHandler<SendRoomMessageCommand, MessageResponse>
{
    public async Task<Result<MessageResponse>> HandleAsync(SendRoomMessageCommand request, CancellationToken cancellationToken)
    {
        Result<MessageContent> content = MessageContent.Create(request.Content);

        if (content.IsFailure)
        {
            return Result.Failure<MessageResponse>(ValidationError.Collect(content));
        }

        var roomId = new RoomId(request.RoomId);
        var senderId = new UserId(request.SenderId);

        Room? room = await dbContext.Rooms
            .AsNoTracking()
            .Include(room => room.Members)
            .FirstOrDefaultAsync(room => room.Id == roomId, cancellationToken);

        if (room is null)
        {
            return Result.Failure<MessageResponse>(RoomErrors.NotFound);
        }

        if (!room.IsMember(senderId))
        {
            return Result.Failure<MessageResponse>(RoomErrors.NotMember);
        }

        User? sender = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == senderId, cancellationToken);

        if (sender is null)
        {
            return Result.Failure<MessageResponse>(UserErrors.NotFound);
        }

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // Normally created with the room; this also heals a room whose conversation insert failed.
        Conversation conversation = await conversationRepository.GetByRoomIdAsync(room.Id, cancellationToken)
            ?? await conversationRepository.AddRoomConversationIfMissingAsync(Conversation.CreateForRoom(room.Id, now), cancellationToken);

        var message = Message.Create(conversation, sender, content.Value, now);

        await messageRepository.AddAsync(message, cancellationToken);

        conversation.MarkActivity(now);
        await conversationRepository.MarkActivityAsync(conversation, cancellationToken);

        return MessagePaging.ToResponse(message, conversation);
    }
}
