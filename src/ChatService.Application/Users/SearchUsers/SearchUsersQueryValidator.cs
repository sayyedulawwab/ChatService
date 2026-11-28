using ChatService.Domain.Users;
using FluentValidation;

namespace ChatService.Application.Users.SearchUsers;

public class SearchUsersQueryValidator : AbstractValidator<SearchUsersQuery>
{
    public SearchUsersQueryValidator()
    {
        // No stored name is longer, so a longer search can't match anything.
        RuleFor(q => q.Search).MaximumLength(UserName.MaxLength);
    }
}
