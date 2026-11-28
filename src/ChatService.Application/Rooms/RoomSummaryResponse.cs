namespace ChatService.Application.Rooms;

public sealed class RoomSummaryResponse
{
    public long Id { get; init; }
    public required string Name { get; init; }
    public bool IsPrivate { get; init; }
    public int MemberCount { get; init; }
    public bool IsMember { get; init; }
}
