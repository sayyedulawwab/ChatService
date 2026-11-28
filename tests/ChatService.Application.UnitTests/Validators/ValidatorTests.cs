using ChatService.Application.Conversations.SendDirectMessage;
using ChatService.Application.Conversations.SendRoomMessage;
using ChatService.Application.Rooms.CreateRoom;
using ChatService.Application.Rooms.JoinRoom;
using ChatService.Application.Rooms.JoinRoomByInvite;
using ChatService.Application.Users.Register;
using FluentValidation.Results;

namespace ChatService.Application.UnitTests.Validators;

public class ValidatorTests
{
    private static string[] FailedProperties(ValidationResult result) =>
        result.Errors.Select(error => error.PropertyName).Distinct().ToArray();

    [Fact]
    public void RegisterUser_Should_Pass_ForValidInput()
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand("Al", "al@example.test", "secret"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("A", "al@example.test", "secret", "name")]
    [InlineData("  A  ", "al@example.test", "secret", "name")]
    [InlineData("Al", "not-an-email", "secret", "email")]
    [InlineData("Al", "", "secret", "email")]
    [InlineData("Al", "al@example.test", "12345", "password")]
    public void RegisterUser_Should_Fail_OnTheInvalidField(string name, string email, string password, string property)
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand(name, email, password));

        Assert.Equal([property], FailedProperties(result));
    }

    [Fact]
    public void RegisterUser_Should_Fail_WhenNameLongerThan50()
    {
        var result = new RegisterUserCommandValidator().Validate(new RegisterUserCommand(new string('a', 51), "al@example.test", "secret"));

        Assert.Equal(["name"], FailedProperties(result));
    }

    [Theory]
    [InlineData("General", null)]
    [InlineData("General", "")]
    [InlineData("General", "pw")]
    public void CreateRoom_Should_Pass_ForPublicAndPrivateRooms(string name, string? password)
    {
        Assert.True(new CreateRoomCommandValidator().Validate(new CreateRoomCommand(name, password, 1)).IsValid);
    }

    [Theory]
    [InlineData("", "name")]
    [InlineData("   ", "name")]
    public void CreateRoom_Should_Fail_WhenNameBlank(string name, string property)
    {
        var result = new CreateRoomCommandValidator().Validate(new CreateRoomCommand(name, null, 1));

        Assert.Equal([property], FailedProperties(result));
    }

    [Fact]
    public void CreateRoom_Should_Fail_WhenNameOrPasswordTooLong()
    {
        var result = new CreateRoomCommandValidator().Validate(new CreateRoomCommand(new string('a', 101), new string('p', 101), 1));

        Assert.Equal(["name", "password"], FailedProperties(result));
    }

    [Fact]
    public void JoinRoom_Should_Fail_WhenPasswordLongerThan100()
    {
        Assert.True(new JoinRoomCommandValidator().Validate(new JoinRoomCommand(1, 2, null)).IsValid);
        Assert.Equal(["password"], FailedProperties(new JoinRoomCommandValidator().Validate(new JoinRoomCommand(1, 2, new string('p', 101)))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0123456789abcdef0123456789abcdef0")]
    public void JoinRoomByInvite_Should_Fail_WhenCodeEmptyOrLongerThanColumn(string inviteCode)
    {
        var result = new JoinRoomByInviteCommandValidator().Validate(new JoinRoomByInviteCommand(inviteCode, 1));

        Assert.Equal(["inviteCode"], FailedProperties(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SendRoomMessage_Should_Fail_WhenContentBlank(string content)
    {
        var result = new SendRoomMessageCommandValidator().Validate(new SendRoomMessageCommand(1, 2, content));

        Assert.Equal(["content"], FailedProperties(result));
    }

    [Fact]
    public void SendRoomMessage_Should_Allow4000CharactersAndRejectMore()
    {
        var validator = new SendRoomMessageCommandValidator();

        Assert.True(validator.Validate(new SendRoomMessageCommand(1, 2, new string('x', 4000))).IsValid);
        Assert.Equal(["content"], FailedProperties(validator.Validate(new SendRoomMessageCommand(1, 2, new string('x', 4001)))));
    }

    [Fact]
    public void SendRoomMessage_Should_Fail_WhenRoomIdNotPositive()
    {
        var result = new SendRoomMessageCommandValidator().Validate(new SendRoomMessageCommand(0, 2, "hi"));

        Assert.Equal(["roomId"], FailedProperties(result));
    }

    [Fact]
    public void SendDirectMessage_Should_ValidateRecipientAndContent()
    {
        var validator = new SendDirectMessageCommandValidator();

        Assert.True(validator.Validate(new SendDirectMessageCommand(1, 2, "hi")).IsValid);
        Assert.Equal(["recipientId", "content"], FailedProperties(validator.Validate(new SendDirectMessageCommand(1, 0, " "))));
        Assert.Equal(["content"], FailedProperties(validator.Validate(new SendDirectMessageCommand(1, 2, new string('x', 4001)))));
    }
}
