using ChatService.Domain.Rooms;
using FluentValidation;

namespace ChatService.Application.Rooms;

internal static class InviteCodeRules
{
    public static IRuleBuilderOptions<T, string> InviteCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(Room.InviteCodeMaxLength);
}
