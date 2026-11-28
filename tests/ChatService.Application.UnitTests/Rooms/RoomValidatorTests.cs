using ChatService.Application.Rooms.CreateRoom;
using ChatService.Application.Rooms.GetRoomByInvite;
using ChatService.Application.Rooms.GetRoomMessages;
using ChatService.Application.Rooms.JoinRoom;
using ChatService.Application.Rooms.JoinRoomByInvite;
using ChatService.Application.Rooms.LeaveRoom;
using FluentValidation.Results;

namespace ChatService.Application.UnitTests.Rooms;

public class RoomValidatorTests
{
    private static readonly CreateRoomCommand ValidCreate = new("General", null, Guid.NewGuid());
    private static readonly GetRoomMessagesQuery ValidMessages = new(Guid.NewGuid(), Guid.NewGuid(), 1, 50);

    [Fact]
    public void CreateValidate_Should_ReturnNoErrors_WhenCommandIsValid()
    {
        ValidationResult result = new CreateRoomCommandValidator().Validate(ValidCreate);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateValidate_Should_ReturnError_WhenNameIsBlank(string name)
    {
        ValidationResult result = new CreateRoomCommandValidator().Validate(ValidCreate with { Name = name });

        ValidationAssert.HasSingleError(result, nameof(CreateRoomCommand.Name));
    }

    [Fact]
    public void CreateValidate_Should_ReturnError_WhenNameIsLongerThan100Characters()
    {
        ValidationResult result = new CreateRoomCommandValidator().Validate(ValidCreate with { Name = new string('a', 101) });

        ValidationAssert.HasSingleError(result, nameof(CreateRoomCommand.Name));
    }

    [Fact]
    public void CreateValidate_Should_ReturnError_WhenPasswordIsLongerThan72BytesInUtf8()
    {
        ValidationResult result = new CreateRoomCommandValidator().Validate(ValidCreate with { Password = new string('é', 37) });

        ValidationAssert.HasSingleError(result, nameof(CreateRoomCommand.Password));
    }

    [Fact]
    public void JoinValidate_Should_ReturnError_WhenRoomIdIsEmpty()
    {
        ValidationResult result = new JoinRoomCommandValidator().Validate(new JoinRoomCommand(Guid.Empty, Guid.NewGuid(), null));

        ValidationAssert.HasSingleError(result, nameof(JoinRoomCommand.RoomId));
    }

    [Fact]
    public void JoinByInviteValidate_Should_ReturnError_WhenCodeIsLongerThan32Characters()
    {
        ValidationResult result = new JoinRoomByInviteCommandValidator().Validate(new JoinRoomByInviteCommand(new string('a', 33), Guid.NewGuid()));

        ValidationAssert.HasSingleError(result, nameof(JoinRoomByInviteCommand.InviteCode));
    }

    [Fact]
    public void GetByInviteValidate_Should_ReturnError_WhenCodeIsEmpty()
    {
        ValidationResult result = new GetRoomByInviteQueryValidator().Validate(new GetRoomByInviteQuery("", Guid.NewGuid()));

        ValidationAssert.HasSingleError(result, nameof(GetRoomByInviteQuery.InviteCode));
    }

    [Fact]
    public void LeaveValidate_Should_ReturnError_WhenRoomIdIsEmpty()
    {
        ValidationResult result = new LeaveRoomCommandValidator().Validate(new LeaveRoomCommand(Guid.Empty, Guid.NewGuid()));

        ValidationAssert.HasSingleError(result, nameof(LeaveRoomCommand.RoomId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10_001)]
    public void MessagesValidate_Should_ReturnError_WhenPageIsOutOfRange(int page)
    {
        ValidationResult result = new GetRoomMessagesQueryValidator().Validate(ValidMessages with { Page = page });

        ValidationAssert.HasSingleError(result, nameof(GetRoomMessagesQuery.Page));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void MessagesValidate_Should_ReturnError_WhenPageSizeIsOutOfRange(int pageSize)
    {
        ValidationResult result = new GetRoomMessagesQueryValidator().Validate(ValidMessages with { PageSize = pageSize });

        ValidationAssert.HasSingleError(result, nameof(GetRoomMessagesQuery.PageSize));
    }
}
