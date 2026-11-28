using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Conversations;

public record MessageContent
{
    public const int MaxLength = 4000;

    public static readonly Error Invalid = new("MessageContent.Invalid", "A message can't be empty or longer than 4000 characters", HttpStatusCode.BadRequest);

    private MessageContent(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<MessageContent> Create(string? value)
    {
        string? trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength)
        {
            return Result.Failure<MessageContent>(Invalid);
        }

        return new MessageContent(trimmed);
    }
}
