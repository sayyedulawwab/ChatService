using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Rooms;

public record RoomName
{
    public const int MaxLength = 100;

    public static readonly Error Invalid = new("RoomName.Invalid", "The room name is required and can't be longer than 100 characters", HttpStatusCode.BadRequest);

    private RoomName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<RoomName> Create(string? value)
    {
        string? trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength)
        {
            return Result.Failure<RoomName>(Invalid);
        }

        return new RoomName(trimmed);
    }
}
