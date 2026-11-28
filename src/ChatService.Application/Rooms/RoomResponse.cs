namespace ChatService.Application.Rooms;

public class RoomResponse
{
    public required string Name { get; init; }
    public required List<MemberResponse> Members { get; init; }
}

public class MemberResponse
{
    public required string Name { get; init; }
    public required string Role { get; init; }
    public DateTime JoinedOn { get; init; }
}
