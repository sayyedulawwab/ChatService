namespace ChatService.Domain.Rooms;

public record MemberId(Guid Value)
{
    public static MemberId New() => new(Guid.CreateVersion7());
}
