using ChatService.Application.Abstractions.Data;
using ChatService.Application.Abstractions.Messaging;
using ChatService.Domain.Abstractions;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Application.Rooms.CheckMembership;

internal sealed class CheckMembershipQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<CheckMembershipQuery, bool>
{
    public async Task<Result<bool>> HandleAsync(CheckMembershipQuery request, CancellationToken cancellationToken)
    {
        Result membership = await RoomAccess.CheckMemberAsync(dbContext, new RoomId(request.RoomId), new UserId(request.UserId), cancellationToken);

        if (membership.IsFailure)
        {
            return Result.Failure<bool>(membership.Error);
        }

        return true;
    }
}
