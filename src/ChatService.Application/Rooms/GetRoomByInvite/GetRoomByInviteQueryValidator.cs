using FluentValidation;

namespace ChatService.Application.Rooms.GetRoomByInvite;

public class GetRoomByInviteQueryValidator : AbstractValidator<GetRoomByInviteQuery>
{
    public GetRoomByInviteQueryValidator()
    {
        RuleFor(q => q.InviteCode).InviteCode();
    }
}
