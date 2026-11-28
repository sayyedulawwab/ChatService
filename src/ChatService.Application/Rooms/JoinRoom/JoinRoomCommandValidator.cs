using FluentValidation;

namespace ChatService.Application.Rooms.JoinRoom;

public class JoinRoomCommandValidator : AbstractValidator<JoinRoomCommand>
{
    public JoinRoomCommandValidator()
    {
        RuleFor(c => c.RoomId).NotEmpty();
        RuleFor(c => c.Password).RoomPassword();
    }
}
