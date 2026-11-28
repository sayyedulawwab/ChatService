using FluentValidation;

namespace ChatService.Application.Conversations.SendDirectMessage;

internal sealed class SendDirectMessageCommandValidator : AbstractValidator<SendDirectMessageCommand>
{
    public SendDirectMessageCommandValidator()
    {
        RuleFor(command => command.recipientId).GreaterThan(0);
        RuleFor(command => command.content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("A message can't be empty.")
            .MaximumLength(MessagePaging.MaxContentLength);
    }
}
