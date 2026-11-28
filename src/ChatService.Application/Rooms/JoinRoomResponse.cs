namespace ChatService.Application.Rooms;

public sealed class JoinRoomResponse
{
    public required RoomSummaryResponse Room { get; init; }
    /// <summary>The new membership, or null when the user was already a member.</summary>
    public MemberResponse? NewMember { get; init; }
}
