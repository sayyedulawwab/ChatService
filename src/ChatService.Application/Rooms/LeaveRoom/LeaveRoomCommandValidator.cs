using FluentValidation;

namespace ChatService.Application.Rooms.LeaveRoom;

public class LeaveRoomCommandValidator : AbstractValidator<LeaveRoomCommand>
{
    public LeaveRoomCommandValidator()
    {
        RuleFor(c => c.RoomId).NotEmpty();
    }
}
