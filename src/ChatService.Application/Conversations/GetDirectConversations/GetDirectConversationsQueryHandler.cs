using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;

namespace ChatService.Application.Conversations.GetDirectConversations;

internal sealed class GetDirectConversationsQueryHandler : IQueryHandler<GetDirectConversationsQuery, List<DirectConversationResponse>>
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;

    public GetDirectConversationsQueryHandler(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        IUserRepository userRepository)
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _userRepository = userRepository;
    }

    public async Task<Result<List<DirectConversationResponse>>> Handle(GetDirectConversationsQuery request, CancellationToken cancellationToken)
    {
        var conversations = await _conversationRepository.GetDirectForUser(request.userId);

        var otherUserIds = conversations
            .Select(conversation => conversation.OtherParticipant(request.userId))
            .Distinct()
            .ToList();

        var namesById = (await _userRepository.GetByIds(otherUserIds))
            .ToDictionary(user => user.Id, user => user.Name);

        // One query per conversation for its last message; fine at this scale, and a
        // denormalized last-message field on the conversation would remove it.
        var lastMessages = await Task.WhenAll(
            conversations.Select(conversation => _messageRepository.GetLastAsync(conversation.Id)));

        var response = conversations
            .Select((conversation, index) =>
            {
                var otherUserId = conversation.OtherParticipant(request.userId);
                var lastMessage = lastMessages[index];

                return new DirectConversationResponse
                {
                    ConversationId = conversation.Id,
                    UserId = otherUserId,
                    UserName = namesById.GetValueOrDefault(otherUserId, "Unknown user"),
                    LastMessage = lastMessage is null ? null : MessagePaging.ToResponse(lastMessage, roomId: null),
                    UpdatedOn = conversation.UpdatedOn
                };
            })
            .OrderByDescending(conversation => conversation.UpdatedOn)
            .ToList();

        return response;
    }
}
