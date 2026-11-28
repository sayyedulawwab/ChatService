namespace ChatService.Application.Rooms;

public sealed class RoomDetailsResponse
{
    public long Id { get; init; }
    public required string Name { get; init; }
    public bool IsPrivate { get; init; }
    public bool IsMember { get; init; }
    /// <summary>Only members see the invite code.</summary>
    public string? InviteCode { get; init; }
    public DateTime CreatedOn { get; init; }
    /// <summary>Empty for non-members.</summary>
    public required List<MemberResponse> Members { get; init; }
}
