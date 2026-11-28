using ChatService.Application.Abstractions.Messaging;

namespace ChatService.Application.Rooms.CheckMembership;

/// <summary>Succeeds when the user is a member; fails with Room.NotFound or Room.NotMember otherwise.</summary>
public record CheckMembershipQuery(long roomId, long userId) : IQuery<bool>;
