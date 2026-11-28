namespace ChatService.Domain.Rooms;

public interface IRoomRepository
{
    Task<Room?> GetById(long id);
    Task<Room?> GetByIdWithMembers(long id);
    Task<Room?> GetByInviteCodeWithMembers(string inviteCode);
    /// <summary>Public rooms plus the private rooms <paramref name="userId"/> is a member of, with members loaded.</summary>
    Task<List<Room>> GetVisibleTo(long userId);
    Task<List<long>> GetRoomIdsForMember(long userId);
    Task<bool> IsMember(long roomId, long userId);
    void Add(Room room);
    void Update(Room room);
    void Remove(Room room);
}
