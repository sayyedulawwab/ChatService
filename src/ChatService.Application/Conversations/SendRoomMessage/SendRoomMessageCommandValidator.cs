using FluentValidation;

namespace ChatService.Application.Conversations.SendRoomMessage;

internal sealed class SendRoomMessageCommandValidator : AbstractValidator<SendRoomMessageCommand>
{
    public SendRoomMessageCommandValidator()
    {
        RuleFor(command => command.roomId).GreaterThan(0);
        RuleFor(command => command.content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("A message can't be empty.")
            .MaximumLength(MessagePaging.MaxContentLength);
    }
}
