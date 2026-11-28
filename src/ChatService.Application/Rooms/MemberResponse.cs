namespace ChatService.Application.Rooms;

public sealed class MemberResponse
{
    public Guid UserId { get; init; }
    public required string Name { get; init; }
    public required string Role { get; init; }
    public DateTime JoinedOnUtc { get; init; }
}
