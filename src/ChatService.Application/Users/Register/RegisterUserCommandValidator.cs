using System.Text;
using ChatService.Application.Abstractions.Auth;
using ChatService.Domain.Users;
using FluentValidation;

namespace ChatService.Application.Users.Register;

public class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public const int MinPasswordLength = 8;

    public RegisterUserCommandValidator()
    {
        RuleFor(c => c.Name)
            .Must(name => name?.Trim().Length is >= UserName.MinLength and <= UserName.MaxLength)
            .WithMessage($"'Name' must be between {UserName.MinLength} and {UserName.MaxLength} characters.");
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(Email.MaxLength);
        RuleFor(c => c.Password)
            .NotEmpty()
            .MinimumLength(MinPasswordLength)
            .Must(password => password is null || Encoding.UTF8.GetByteCount(password) <= IAuthService.MaxPasswordBytes)
            .WithMessage($"'Password' must be at most {IAuthService.MaxPasswordBytes} bytes in UTF-8.");
    }
}
