using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.GetMemberRoomIds;

/// <summary>Ids of the rooms a user belongs to; the hub subscribes a new connection to them.</summary>
public record GetMemberRoomIdsQuery(Guid UserId) : IQuery<IReadOnlyList<Guid>>;
