namespace ChatService.API.Controllers.Auth;

public record RegisterUserRequest(string Name, string Email, string Password);
