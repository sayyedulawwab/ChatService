using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.GetCurrentUser;

public record GetCurrentUserQuery(Guid UserId) : IQuery<UserResponse>;
