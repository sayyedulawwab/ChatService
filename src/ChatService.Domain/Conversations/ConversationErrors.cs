using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Conversations;

public static class ConversationErrors
{
    public static readonly Error CannotMessageYourself = new(
        "Conversation.CannotMessageYourself",
        "You cannot send a direct message to yourself",
        HttpStatusCode.BadRequest);
}
