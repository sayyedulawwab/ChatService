using System.Security.Cryptography;
using ChatService.Application.Abstractions.Auth;
using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Application.Conversations;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Application.Rooms.CreateRoom;

internal sealed class CreateRoomCommandHandler(
    IApplicationDbContext dbContext,
    IConversationRepository conversationRepository,
    IAuthService authService,
    TimeProvider timeProvider)
    : ICommandHandler<CreateRoomCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        Result<RoomName> name = RoomName.Create(request.Name);

        if (name.IsFailure)
        {
            return Result.Failure<Guid>(ValidationError.Collect(name));
        }

        var creatorId = new UserId(request.UserId);

        bool creatorExists = await dbContext.Users.AnyAsync(user => user.Id == creatorId, cancellationToken);

        if (!creatorExists)
        {
            return Result.Failure<Guid>(UserErrors.NotFound);
        }

        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        string? passwordHash = string.IsNullOrWhiteSpace(request.Password)
            ? null
            : authService.HashPassword(request.Password);

        var room = Room.Create(name.Value, passwordHash, NewInviteCode(), creatorId, now);

        dbContext.Rooms.Add(room);

        await dbContext.SaveChangesAsync(cancellationToken);

        // The room and its conversation live in different stores, so this is a second write. The room
        // is already committed, so a failure here is logged, not returned: the first message creates it.
        await conversationRepository.TryAddRoomConversationAsync(Conversation.CreateForRoom(room.Id, now), cancellationToken);

        return room.Id.Value;
    }

    // 64 random bits, URL-safe. The unique index on the column rejects the (very unlikely) collision,
    // which then surfaces as a 409 and the client can retry.
    private static string NewInviteCode() =>
        Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
}
