using ChatService.Application.Users.Refresh;
using FluentValidation;

namespace ChatService.Application.Users.Logout;

public class LogoutUserCommandValidator : AbstractValidator<LogoutUserCommand>
{
    public LogoutUserCommandValidator()
    {
        RuleFor(c => c.RefreshToken).NotEmpty().MaximumLength(RefreshAccessTokenCommandValidator.MaxLength);
    }
}
