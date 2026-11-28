using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Users.Register;

public record RegisterUserCommand(string Name, string Email, string Password) : ICommand<Guid>;
