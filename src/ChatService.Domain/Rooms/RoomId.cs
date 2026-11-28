namespace ChatService.Domain.Rooms;

public record RoomId(Guid Value)
{
    public static RoomId New() => new(Guid.CreateVersion7());
}
