namespace ChatService.Application.Rooms;

public sealed class JoinRoomResponse
{
    public required RoomSummaryResponse Room { get; init; }

    /// <summary>The new membership, or null when the user was already a member. The API announces it to the room.</summary>
    public MemberResponse? NewMember { get; init; }
}
