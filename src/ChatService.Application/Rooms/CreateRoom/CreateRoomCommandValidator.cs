using ChatService.Domain.Rooms;
using FluentValidation;

namespace ChatService.Application.Rooms.CreateRoom;

public class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(c => c.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("A room needs a name.")
            .MaximumLength(RoomName.MaxLength);
        RuleFor(c => c.Password).RoomPassword();
    }
}
