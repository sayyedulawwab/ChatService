using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.Login;

public record LoginUserCommand(string Email, string Password) : ICommand<AuthTokensResponse>;
