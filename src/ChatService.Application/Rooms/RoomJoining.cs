using ChatService.Application.Abstractions.Data;
using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms;

/// <summary>The part of joining shared by password and invite-link joins, once access is decided.</summary>
internal static class RoomJoining
{
    /// <param name="room">Tracked, with its members loaded.</param>
    public static async Task<Result<JoinRoomResponse>> AddMemberAsync(
        IApplicationDbContext dbContext,
        Room room,
        UserId userId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        User? user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);

        if (user is null)
        {
            return Result.Failure<JoinRoomResponse>(UserErrors.NotFound);
        }

        Result<Member> member = room.AddMember(userId, now);

        if (member.IsFailure)
        {
            return Result.Failure<JoinRoomResponse>(member.Error);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintException)
        {
            // A concurrent join for the same user won the unique (user, room) index.
            return Result.Failure<JoinRoomResponse>(RoomErrors.MemberAlreadyExists);
        }

        return new JoinRoomResponse
        {
            Room = RoomResponses.Summary(room, userId),
            NewMember = RoomResponses.Member(member.Value, user.Name.Value)
        };
    }
}
