using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Conversations;

public static class ConversationErrors
{
    public static readonly Error InvalidGroupConversation = Error.BadRequest(
        "Conversation.InvalidGroupConversation",
        "Group conversations require a RoomId and should not have participants in the list");

    public static readonly Error InvalidDirectConversation = Error.NotFound(
        "Conversation.InvalidDirectConversation",
        "User to user conversation requires exactly two participants and no RoomId");
}
