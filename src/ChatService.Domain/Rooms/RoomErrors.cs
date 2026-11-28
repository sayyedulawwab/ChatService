using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Rooms;
public static class RoomErrors
{
    public static readonly Error MemberAlreadyExists = Error.Conflict(
        "Room.MemberAlreadyExists",
        "Member with provided userId already exists");

    public static readonly Error NotFound = Error.NotFound(
        "Room.NotFound",
        "The room with the specified id was not found");

}