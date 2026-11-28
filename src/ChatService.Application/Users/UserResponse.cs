namespace ChatService.Application.Users;

public sealed class UserResponse
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
}
