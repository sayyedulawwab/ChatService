using FluentValidation;

namespace ChatService.Application.Users.Register;

internal sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator()
    {
        RuleFor(command => command.name)
            .Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length >= 2)
            .WithMessage("Name must be at least 2 characters.")
            .MaximumLength(50);

        RuleFor(command => command.email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(200);

        RuleFor(command => command.password)
            .NotEmpty()
            .MinimumLength(6)
            .MaximumLength(100);
    }
}
