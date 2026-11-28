using ChatService.Domain.Rooms;
using ChatService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Infrastructure.Repositories;

internal sealed class RoomRepository : IRoomRepository
{
    private readonly EfDbContext _dbContext;
    public RoomRepository(EfDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(Room room)
    {
        _dbContext.Set<Room>().Add(room);
    }

    public async Task<Room?> GetById(long id)
    {
        var room = await _dbContext.Set<Room>().FindAsync(id);

        return room;
    }

    public async Task<Room?> GetByIdWithMembers(long id)
    {
        var room = await _dbContext.Set<Room>()
            .Include(room => room.Members)
            .ThenInclude(member => member.User)
            .FirstOrDefaultAsync(room => room.Id == id);

        return room;
    }

    public async Task<Room?> GetByInviteCodeWithMembers(string inviteCode)
    {
        var room = await _dbContext.Set<Room>()
            .Include(room => room.Members)
            .ThenInclude(member => member.User)
            .FirstOrDefaultAsync(room => room.InviteCode == inviteCode);

        return room;
    }

    public async Task<List<Room>> GetVisibleTo(long userId)
    {
        return await _dbContext.Set<Room>()
            .AsNoTracking()
            .Include(room => room.Members)
            .Where(room => room.PasswordHash == null || room.Members.Any(member => member.UserId == userId))
            .ToListAsync();
    }

    public async Task<List<long>> GetRoomIdsForMember(long userId)
    {
        return await _dbContext.Set<Member>()
            .Where(member => member.UserId == userId)
            .Select(member => member.RoomId)
            .ToListAsync();
    }

    public async Task<bool> IsMember(long roomId, long userId)
    {
        return await _dbContext.Set<Member>()
            .AnyAsync(member => member.RoomId == roomId && member.UserId == userId);
    }

    public void Remove(Room room)
    {
        _dbContext.Set<Room>().Remove(room);
    }

    public void Update(Room room)
    {
        _dbContext.Set<Room>().Update(room);
    }
}
