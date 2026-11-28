using ChatService.Application.Conversations;
using FluentValidation;

namespace ChatService.Application.Rooms.GetRoomMessages;

public class GetRoomMessagesQueryValidator : AbstractValidator<GetRoomMessagesQuery>
{
    public GetRoomMessagesQueryValidator()
    {
        RuleFor(q => q.RoomId).NotEmpty();
        RuleFor(q => q.Page).InclusiveBetween(1, MessagePaging.MaxPage);
        RuleFor(q => q.PageSize).InclusiveBetween(1, MessagePaging.MaxPageSize);
    }
}
