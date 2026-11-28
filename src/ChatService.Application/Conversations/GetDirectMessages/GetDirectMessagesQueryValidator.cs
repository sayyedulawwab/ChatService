using FluentValidation;

namespace ChatService.Application.Conversations.GetDirectMessages;

public class GetDirectMessagesQueryValidator : AbstractValidator<GetDirectMessagesQuery>
{
    public GetDirectMessagesQueryValidator()
    {
        RuleFor(q => q.OtherUserId).NotEmpty();
        RuleFor(q => q.Page).InclusiveBetween(1, MessagePaging.MaxPage);
        RuleFor(q => q.PageSize).InclusiveBetween(1, MessagePaging.MaxPageSize);
    }
}
