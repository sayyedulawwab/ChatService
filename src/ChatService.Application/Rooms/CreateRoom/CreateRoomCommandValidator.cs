using FluentValidation;

namespace ChatService.Application.Rooms.CreateRoom;

internal sealed class CreateRoomCommandValidator : AbstractValidator<CreateRoomCommand>
{
    public CreateRoomCommandValidator()
    {
        RuleFor(command => command.name)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("A room needs a name.")
            .MaximumLength(100);

        RuleFor(command => command.password)
            .MaximumLength(100);
    }
}
