using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Conversations.GetDirectConversations;

internal sealed class GetDirectConversationsQueryHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IMessageRepository messageRepository)
    : IQueryHandler<GetDirectConversationsQuery, IReadOnlyList<DirectConversationResponse>>
{
    public async Task<Result<IReadOnlyList<DirectConversationResponse>>> HandleAsync(GetDirectConversationsQuery request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        IReadOnlyList<Conversation> conversations = await conversationRepository.GetDirectForUserAsync(userId, cancellationToken);

        List<UserId> otherUserIds = [.. conversations.Select(conversation => conversation.OtherParticipant(userId)).Distinct()];

        Dictionary<Guid, string> namesById = await dbContext.Users
            .AsNoTracking()
            .Where(user => otherUserIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id.Value, user => user.Name.Value, cancellationToken);

        // One query per conversation for its last message; fine at this scale, and a
        // denormalized last-message field on the conversation would remove it.
        List<DirectConversationResponse> response = [];

        foreach (Conversation conversation in conversations)
        {
            UserId otherUserId = conversation.OtherParticipant(userId);
            Message? lastMessage = await messageRepository.GetLastAsync(conversation.Id, cancellationToken);

            response.Add(new DirectConversationResponse
            {
                ConversationId = conversation.Id.Value,
                UserId = otherUserId.Value,
                UserName = namesById.GetValueOrDefault(otherUserId.Value, "Unknown user"),
                LastMessage = lastMessage is null ? null : MessagePaging.ToResponse(lastMessage, conversation),
                UpdatedOnUtc = conversation.UpdatedOnUtc
            });
        }

        return response;
    }
}
