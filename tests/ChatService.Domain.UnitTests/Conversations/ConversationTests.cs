using ChatService.Domain.Abstractions;
using ChatService.Domain.Conversations;
using ChatService.Domain.Rooms;
using ChatService.Domain.Users;

namespace ChatService.Domain.UnitTests.Conversations;

public class ConversationTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreateForRoom_Should_BeGroupWithoutParticipants()
    {
        var roomId = RoomId.New();

        var conversation = Conversation.CreateForRoom(roomId, Now);

        Assert.True(conversation.IsGroup);
        Assert.Equal(roomId, conversation.RoomId);
        Assert.Empty(conversation.Participants);
        Assert.Null(conversation.DirectKey);
    }

    [Fact]
    public void CreateDirect_Should_SortParticipants_WhicheverUserStartsIt()
    {
        UserId first = new(Guid.Parse("00000000-0000-0000-0000-000000000002"));
        UserId second = new(Guid.Parse("00000000-0000-0000-0000-000000000001"));

        Conversation conversation = Conversation.CreateDirect(first, second, Now).Value;

        Assert.False(conversation.IsGroup);
        Assert.Null(conversation.RoomId);
        Assert.Equal([second, first], conversation.Participants);
    }

    [Fact]
    public void CreateDirect_Should_ReturnCannotMessageYourself_WhenUsersAreTheSame()
    {
        var userId = UserId.New();

        Result<Conversation> result = Conversation.CreateDirect(userId, userId, Now);

        Assert.Equal(ConversationErrors.CannotMessageYourself, result.Error);
    }

    [Fact]
    public void DirectKeyFor_Should_BeTheSame_WhenUsersAreSwapped()
    {
        var first = UserId.New();
        var second = UserId.New();

        Assert.Equal(Conversation.DirectKeyFor(first, second), Conversation.DirectKeyFor(second, first));
    }

    [Fact]
    public void CreateDirect_Should_SetDirectKeyForThePair()
    {
        var first = UserId.New();
        var second = UserId.New();

        Conversation conversation = Conversation.CreateDirect(first, second, Now).Value;

        Assert.Equal(Conversation.DirectKeyFor(first, second), conversation.DirectKey);
    }

    [Fact]
    public void OtherParticipant_Should_ReturnTheOtherUser()
    {
        var first = UserId.New();
        var second = UserId.New();
        Conversation conversation = Conversation.CreateDirect(first, second, Now).Value;

        Assert.Equal(second, conversation.OtherParticipant(first));
        Assert.Equal(first, conversation.OtherParticipant(second));
    }

    [Fact]
    public void OtherParticipant_Should_Throw_WhenUserIsNotAParticipant()
    {
        Conversation conversation = Conversation.CreateDirect(UserId.New(), UserId.New(), Now).Value;

        Assert.Throws<InvalidOperationException>(() => conversation.OtherParticipant(UserId.New()));
    }

    [Fact]
    public void MarkActivity_Should_MoveUpdatedOnForward_WhenLater()
    {
        var conversation = Conversation.CreateForRoom(RoomId.New(), Now);

        conversation.MarkActivity(Now.AddMinutes(1));

        Assert.Equal(Now.AddMinutes(1), conversation.UpdatedOnUtc);
    }

    [Fact]
    public void MarkActivity_Should_KeepUpdatedOn_WhenEarlier()
    {
        var conversation = Conversation.CreateForRoom(RoomId.New(), Now);

        conversation.MarkActivity(Now.AddMinutes(-1));

        Assert.Equal(Now, conversation.UpdatedOnUtc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MessageContentCreate_Should_ReturnInvalid_WhenBlank(string? content)
    {
        Result<MessageContent> result = MessageContent.Create(content);

        Assert.Equal(MessageContent.Invalid, result.Error);
    }

    [Fact]
    public void MessageContentCreate_Should_ReturnInvalid_WhenTooLong()
    {
        Result<MessageContent> result = MessageContent.Create(new string('a', MessageContent.MaxLength + 1));

        Assert.Equal(MessageContent.Invalid, result.Error);
    }
}
