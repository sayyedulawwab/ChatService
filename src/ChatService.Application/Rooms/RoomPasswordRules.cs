using System.Text;
using ChatService.Application.Abstractions.Auth;
using FluentValidation;

namespace ChatService.Application.Rooms;

internal static class RoomPasswordRules
{
    // Room passwords are bcrypt hashes too, so the same 72-byte limit applies.
    public static IRuleBuilderOptions<T, string?> RoomPassword<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(password => password is null || Encoding.UTF8.GetByteCount(password) <= IAuthService.MaxPasswordBytes)
            .WithMessage($"'Password' must be at most {IAuthService.MaxPasswordBytes} bytes in UTF-8.");
}
