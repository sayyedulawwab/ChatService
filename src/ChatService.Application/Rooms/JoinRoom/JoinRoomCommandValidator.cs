using FluentValidation;

namespace ChatService.Application.Rooms.JoinRoom;

internal sealed class JoinRoomCommandValidator : AbstractValidator<JoinRoomCommand>
{
    public JoinRoomCommandValidator()
    {
        // Same cap as CreateRoom; it also bounds the PBKDF2 work a wrong guess costs the server.
        RuleFor(command => command.password)
            .MaximumLength(100);
    }
}
