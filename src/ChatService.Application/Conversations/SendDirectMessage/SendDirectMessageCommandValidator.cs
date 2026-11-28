using ChatService.Domain.Conversations;
using FluentValidation;

namespace ChatService.Application.Conversations.SendDirectMessage;

public class SendDirectMessageCommandValidator : AbstractValidator<SendDirectMessageCommand>
{
    public SendDirectMessageCommandValidator()
    {
        RuleFor(c => c.RecipientId).NotEmpty();
        RuleFor(c => c.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("A message can't be empty.")
            .MaximumLength(MessageContent.MaxLength);
    }
}
