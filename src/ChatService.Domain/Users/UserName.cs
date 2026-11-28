using System.Net;
using ChatService.Domain.Abstractions;

namespace ChatService.Domain.Users;

/// <summary>The display name other users see in rooms, direct messages and search.</summary>
public record UserName
{
    public const int MinLength = 2;
    public const int MaxLength = 50;

    public static readonly Error Invalid = new("UserName.Invalid", "The name must be between 2 and 50 characters", HttpStatusCode.BadRequest);

    private UserName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<UserName> Create(string? value)
    {
        string? trimmed = value?.Trim();

        if (trimmed is null || trimmed.Length is < MinLength or > MaxLength)
        {
            return Result.Failure<UserName>(Invalid);
        }

        return new UserName(trimmed);
    }
}
