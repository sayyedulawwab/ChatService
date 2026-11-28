using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.Refresh;

public record RefreshAccessTokenCommand(string RefreshToken) : ICommand<AuthTokensResponse>;
