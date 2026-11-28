namespace ChatService.Application.Users;

public sealed class UserSummaryResponse
{
    public long Id { get; init; }
    public required string Name { get; init; }
}
