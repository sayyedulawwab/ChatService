using ChatService.Application.Conversations.GetDirectMessages;
using ChatService.Application.Conversations.SendDirectMessage;
using ChatService.Application.Conversations.SendRoomMessage;
using FluentValidation.Results;

namespace ChatService.Application.UnitTests.Conversations;

public class MessageValidatorTests
{
    private static readonly SendRoomMessageCommand ValidRoomMessage = new(Guid.NewGuid(), Guid.NewGuid(), "Hello");
    private static readonly SendDirectMessageCommand ValidDirectMessage = new(Guid.NewGuid(), Guid.NewGuid(), "Hello");

    [Fact]
    public void SendRoomValidate_Should_ReturnNoErrors_WhenCommandIsValid()
    {
        ValidationResult result = new SendRoomMessageCommandValidator().Validate(ValidRoomMessage);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SendRoomValidate_Should_ReturnError_WhenContentIsBlank(string content)
    {
        ValidationResult result = new SendRoomMessageCommandValidator().Validate(ValidRoomMessage with { Content = content });

        ValidationAssert.HasSingleError(result, nameof(SendRoomMessageCommand.Content));
    }

    [Fact]
    public void SendRoomValidate_Should_ReturnError_WhenContentIsLongerThan4000Characters()
    {
        ValidationResult result = new SendRoomMessageCommandValidator().Validate(ValidRoomMessage with { Content = new string('a', 4001) });

        ValidationAssert.HasSingleError(result, nameof(SendRoomMessageCommand.Content));
    }

    [Fact]
    public void SendRoomValidate_Should_ReturnError_WhenRoomIdIsEmpty()
    {
        ValidationResult result = new SendRoomMessageCommandValidator().Validate(ValidRoomMessage with { RoomId = Guid.Empty });

        ValidationAssert.HasSingleError(result, nameof(SendRoomMessageCommand.RoomId));
    }

    [Fact]
    public void SendDirectValidate_Should_ReturnError_WhenRecipientIdIsEmpty()
    {
        ValidationResult result = new SendDirectMessageCommandValidator().Validate(ValidDirectMessage with { RecipientId = Guid.Empty });

        ValidationAssert.HasSingleError(result, nameof(SendDirectMessageCommand.RecipientId));
    }

    [Fact]
    public void SendDirectValidate_Should_ReturnError_WhenContentIsBlank()
    {
        ValidationResult result = new SendDirectMessageCommandValidator().Validate(ValidDirectMessage with { Content = " " });

        ValidationAssert.HasSingleError(result, nameof(SendDirectMessageCommand.Content));
    }

    [Fact]
    public void DirectMessagesValidate_Should_ReturnError_WhenPageSizeIsOutOfRange()
    {
        ValidationResult result = new GetDirectMessagesQueryValidator().Validate(new GetDirectMessagesQuery(Guid.NewGuid(), Guid.NewGuid(), 1, 0));

        ValidationAssert.HasSingleError(result, nameof(GetDirectMessagesQuery.PageSize));
    }
}
