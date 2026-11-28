using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Conversations.GetDirectMessages;

internal sealed class GetDirectMessagesQueryHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository)
    : IQueryHandler<GetDirectMessagesQuery, MessagePageResponse>
{
    public async Task<Result<MessagePageResponse>> HandleAsync(GetDirectMessagesQuery request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);
        var otherUserId = new UserId(request.OtherUserId);

        if (userId == otherUserId)
        {
            return Result.Failure<MessagePageResponse>(ConversationErrors.CannotMessageYourself);
        }

        bool otherUserExists = await dbContext.Users.AnyAsync(user => user.Id == otherUserId, cancellationToken);

        if (!otherUserExists)
        {
            return Result.Failure<MessagePageResponse>(UserErrors.NotFound);
        }

        Conversation? conversation = await conversationRepository.GetDirectAsync(userId, otherUserId, cancellationToken);

        if (conversation is null)
        {
            return MessagePageResponse.Empty;
        }

        return await MessagePaging.LoadPageAsync(messageRepository, conversation, request.Page, request.PageSize, cancellationToken);
    }
}
