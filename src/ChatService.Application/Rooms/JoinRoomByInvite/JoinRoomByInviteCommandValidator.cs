using FluentValidation;

namespace ChatService.Application.Rooms.JoinRoomByInvite;

public class JoinRoomByInviteCommandValidator : AbstractValidator<JoinRoomByInviteCommand>
{
    public JoinRoomByInviteCommandValidator()
    {
        RuleFor(c => c.InviteCode).InviteCode();
    }
}
