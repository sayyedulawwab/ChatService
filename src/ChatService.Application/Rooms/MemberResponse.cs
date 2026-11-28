namespace ChatService.Application.Rooms;

public sealed class MemberResponse
{
    public long UserId { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public DateTime JoinedOn { get; init; }
}
