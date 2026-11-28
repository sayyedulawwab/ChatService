using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Users;

public static class UserErrors
{
    public static readonly Error AlreadyExists = new(
        "User.AlreadyExists",
        "User with provided email already exists",
        HttpStatusCode.Conflict);

    public static readonly Error NotFound = new(
        "User.NotFound",
        "The user with the specified identifier was not found",
        HttpStatusCode.NotFound);

    // Same error for an unknown email and a wrong password, so login doesn't reveal which emails are registered.
    public static readonly Error InvalidCredentials = new(
        "User.InvalidCredentials",
        "The email or password is incorrect",
        HttpStatusCode.Unauthorized);

    public static readonly Error InvalidRefreshToken = new(
        "User.InvalidRefreshToken",
        "The refresh token is invalid, expired or already used",
        HttpStatusCode.Unauthorized);
}
