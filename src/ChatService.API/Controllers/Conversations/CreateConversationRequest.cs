namespace ChatService.API.Controllers.Conversations;
public record CreateConversationRequest(long? roomId, List<long> participants);