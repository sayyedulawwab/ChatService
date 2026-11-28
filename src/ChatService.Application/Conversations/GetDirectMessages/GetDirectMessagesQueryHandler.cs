using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;

namespace ChatService.Application.Conversations.GetDirectMessages;

internal sealed class GetDirectMessagesQueryHandler : IQueryHandler<GetDirectMessagesQuery, MessagePageResponse>
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;

    public GetDirectMessagesQueryHandler(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        IUserRepository userRepository)
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _userRepository = userRepository;
    }

    public async Task<Result<MessagePageResponse>> Handle(GetDirectMessagesQuery request, CancellationToken cancellationToken)
    {
        if (request.userId == request.otherUserId)
        {
            return Result.Failure<MessagePageResponse>(ConversationErrors.CannotMessageYourself);
        }

        if (await _userRepository.GetById(request.otherUserId) is null)
        {
            return Result.Failure<MessagePageResponse>(UserErrors.NotFound);
        }

        var conversation = await _conversationRepository.GetDirect(request.userId, request.otherUserId);

        if (conversation is null)
        {
            return MessagePageResponse.Empty;
        }

        return await MessagePaging.LoadPage(_messageRepository, conversation, request.page, request.pageSize);
    }
}
