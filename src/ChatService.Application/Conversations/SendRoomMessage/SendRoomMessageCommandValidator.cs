using ChatService.Domain.Conversations;
using FluentValidation;

namespace ChatService.Application.Conversations.SendRoomMessage;

public class SendRoomMessageCommandValidator : AbstractValidator<SendRoomMessageCommand>
{
    public SendRoomMessageCommandValidator()
    {
        RuleFor(c => c.RoomId).NotEmpty();
        RuleFor(c => c.Content)
            .Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("A message can't be empty.")
            .MaximumLength(MessageContent.MaxLength);
    }
}
