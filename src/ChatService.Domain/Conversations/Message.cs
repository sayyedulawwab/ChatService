using ChatService.Domain.Abstractions;
using ChatService.Domain.Users;

namespace ChatService.Domain.Conversations;

public sealed class Message : Entity<MessageId>
{
    private Message(MessageId id, ConversationId conversationId, UserId senderId, UserName senderName, MessageContent content, DateTime createdOnUtc) : base(id)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        SenderName = senderName;
        Content = content;
        CreatedOnUtc = createdOnUtc;
    }

    public ConversationId ConversationId { get; private set; }
    public UserId SenderId { get; private set; }

    /// <summary>Copied from the sender when the message is written, so history reads need no user lookup.</summary>
    public UserName SenderName { get; private set; }

    public MessageContent Content { get; private set; }
    public DateTime CreatedOnUtc { get; private set; }

    public static Message Create(Conversation conversation, User sender, MessageContent content, DateTime createdOnUtc)
    {
        return new Message(MessageId.New(), conversation.Id, sender.Id, sender.Name, content, createdOnUtc);
    }
}
