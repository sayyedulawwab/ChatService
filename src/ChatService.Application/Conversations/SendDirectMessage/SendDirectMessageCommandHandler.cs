using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Users;

namespace ChatService.Application.Conversations.SendDirectMessage;

internal sealed class SendDirectMessageCommandHandler : ICommandHandler<SendDirectMessageCommand, MessageResponse>
{
    private readonly IConversationRepository _conversationRepository;
    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SendDirectMessageCommandHandler(
        IConversationRepository conversationRepository,
        IMessageRepository messageRepository,
        IUserRepository userRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _userRepository = userRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<MessageResponse>> Handle(SendDirectMessageCommand request, CancellationToken cancellationToken)
    {
        if (request.senderId == request.recipientId)
        {
            return Result.Failure<MessageResponse>(ConversationErrors.CannotMessageYourself);
        }

        var sender = await _userRepository.GetById(request.senderId);
        var recipient = await _userRepository.GetById(request.recipientId);

        if (sender is null || recipient is null)
        {
            return Result.Failure<MessageResponse>(UserErrors.NotFound);
        }

        var now = _dateTimeProvider.UtcNow;

        // Both users sending their first message at once end up in the same conversation.
        var conversation = await _conversationRepository.GetDirect(sender.Id, recipient.Id)
            ?? await _conversationRepository.AddDirectConversationIfMissing(Conversation.CreateDirect(sender.Id, recipient.Id, now));

        var message = Message.Create(conversation.Id, sender.Id, sender.Name, request.content.Trim(), now);

        await _messageRepository.AddAsync(message);

        conversation.MarkActivity(now);
        await _conversationRepository.UpdateAsync(conversation.Id, conversation);

        return MessagePaging.ToResponse(message, roomId: null);
    }
}
