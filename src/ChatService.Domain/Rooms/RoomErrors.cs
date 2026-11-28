using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Rooms;
public static class RoomErrors
{
    public static readonly Error MemberAlreadyExists = Error.Conflict(
        "Room.MemberAlreadyExists",
        "You are already a member of this room");

    public static readonly Error NotFound = Error.NotFound(
        "Room.NotFound",
        "The room with the specified id was not found");

    public static readonly Error InviteNotFound = Error.NotFound(
        "Room.InviteNotFound",
        "This invite link is not valid");

    public static readonly Error InvalidPassword = Error.Forbidden(
        "Room.InvalidPassword",
        "The room password is incorrect");

    public static readonly Error NotMember = Error.Forbidden(
        "Room.NotMember",
        "You are not a member of this room");
}
