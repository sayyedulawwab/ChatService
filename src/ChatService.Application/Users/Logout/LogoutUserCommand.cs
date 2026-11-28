using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.Logout;

public record LogoutUserCommand(string RefreshToken) : ICommand;
