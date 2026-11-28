using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Users;
public static class UserErrors
{
    public static readonly Error AlreadyExists = Error.Conflict(
        "User.AlreadyExists",
        "User with provided email already exists");

    public static readonly Error NotFound = Error.NotFound(
        "User.NotFound",
        "The user with the specified identifier was not found");

    // Same error for an unknown email and a wrong password, so login doesn't reveal which emails are registered.
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "User.InvalidCredentials",
        "The email or password is incorrect");

}
