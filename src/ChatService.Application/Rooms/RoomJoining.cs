using ChatService.Application.Abstractions.Clock;
using ChatService.Application.Exceptions;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms;

/// <summary>The part of joining shared by password and invite-link joins, once access is decided.</summary>
internal static class RoomJoining
{
    public static async Task<Result<JoinRoomResponse>> AddMember(
        Room room,
        long userId,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetById(userId);

        if (user is null)
        {
            return Result.Failure<JoinRoomResponse>(UserErrors.NotFound);
        }

        var member = room.AddMember(userId, Role.Member, dateTimeProvider.UtcNow);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            // A concurrent join for the same user won the unique (user, room) index.
            return Result.Failure<JoinRoomResponse>(RoomErrors.MemberAlreadyExists);
        }

        return new JoinRoomResponse
        {
            Room = room.ToSummary(userId),
            NewMember = member.ToResponse(user)
        };
    }
}
