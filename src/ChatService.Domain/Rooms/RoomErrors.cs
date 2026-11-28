using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Rooms;

public static class RoomErrors
{
    public static readonly Error MemberAlreadyExists = new(
        "Room.MemberAlreadyExists",
        "You are already a member of this room",
        HttpStatusCode.Conflict);

    public static readonly Error NotFound = new(
        "Room.NotFound",
        "The room with the specified id was not found",
        HttpStatusCode.NotFound);

    public static readonly Error InviteNotFound = new(
        "Room.InviteNotFound",
        "This invite link is not valid",
        HttpStatusCode.NotFound);

    public static readonly Error InvalidPassword = new(
        "Room.InvalidPassword",
        "The room password is incorrect",
        HttpStatusCode.Forbidden);

    public static readonly Error NotMember = new(
        "Room.NotMember",
        "You are not a member of this room",
        HttpStatusCode.Forbidden);
}
