using FluentValidation;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

internal sealed class JoinRoomByInviteCommandValidator : AbstractValidator<JoinRoomByInviteCommand>
{
    public JoinRoomByInviteCommandValidator()
    {
        // The rooms.invite_code column is varchar(32).
        RuleFor(command => command.inviteCode)
            .NotEmpty()
            .MaximumLength(32);
    }
}
