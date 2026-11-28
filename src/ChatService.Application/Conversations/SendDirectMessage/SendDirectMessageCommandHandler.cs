using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Conversations.SendDirectMessage;

internal sealed class SendDirectMessageCommandHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository,
    TimeProvider timeProvider)
    : ICommandHandler<SendDirectMessageCommand, MessageResponse>
{
    public async Task<Result<MessageResponse>> HandleAsync(SendDirectMessageCommand request, CancellationToken cancellationToken)
    {
        Result<MessageContent> content = MessageContent.Create(request.Content);

        if (content.IsFailure)
        {
            return Result.Failure<MessageResponse>(ValidationError.Collect(content));
        }

        var senderId = new UserId(request.SenderId);
        var recipientId = new UserId(request.RecipientId);

        if (senderId == recipientId)
        {
            return Result.Failure<MessageResponse>(ConversationErrors.CannotMessageYourself);
        }

        List<User> users = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == senderId || user.Id == recipientId)
            .ToListAsync(cancellationToken);

        User? sender = users.Find(user => user.Id == senderId);

        if (sender is null || users.Count != 2)
        {
            return Result.Failure<MessageResponse>(UserErrors.NotFound);
        }

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        Conversation? conversation = await conversationRepository.GetDirectAsync(senderId, recipientId, cancellationToken);

        if (conversation is null)
        {
            Result<Conversation> created = Conversation.CreateDirect(senderId, recipientId, now);

            if (created.IsFailure)
            {
                return Result.Failure<MessageResponse>(created.Error);
            }

            // Both users sending their first message at once end up in the same conversation.
            conversation = await conversationRepository.AddDirectConversationIfMissingAsync(created.Value, cancellationToken);
        }

        var message = Message.Create(conversation, sender, content.Value, now);

        await messageRepository.AddAsync(message, cancellationToken);

        conversation.MarkActivity(now);
        await conversationRepository.MarkActivityAsync(conversation, cancellationToken);

        return MessagePaging.ToResponse(message, conversation);
    }
}
