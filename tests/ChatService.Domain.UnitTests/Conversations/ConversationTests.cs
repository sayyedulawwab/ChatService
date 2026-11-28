using ChatService.Domain.Conversations;

namespace ChatService.Domain.UnitTests.Conversations;

public class ConversationTests
{
    private static readonly DateTime Now = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Should_CreateGroupConversation_WhenRoomIdAndNoParticipants()
    {
        var conversation = Conversation.Create(roomId: 7, participants: [], isGroup: true, Now);

        Assert.Equal(7, conversation.RoomId);
        Assert.True(conversation.IsGroup);
        Assert.Empty(conversation.Participants);
        Assert.Equal(Now, conversation.CreatedOn);
    }

    [Fact]
    public void Create_Should_Throw_WhenGroupConversationHasNoRoomId()
    {
        Assert.Throws<ArgumentException>(() => Conversation.Create(roomId: null, participants: [], isGroup: true, Now));
    }

    [Fact]
    public void Create_Should_Throw_WhenGroupConversationHasParticipants()
    {
        Assert.Throws<ArgumentException>(() => Conversation.Create(roomId: 7, participants: [1, 2], isGroup: true, Now));
    }

    [Fact]
    public void Create_Should_CreateDirectConversation_WhenTwoParticipantsAndNoRoomId()
    {
        var conversation = Conversation.Create(roomId: null, participants: [1, 2], isGroup: false, Now);

        Assert.Null(conversation.RoomId);
        Assert.False(conversation.IsGroup);
        Assert.Equal([1L, 2L], conversation.Participants);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Create_Should_Throw_WhenDirectConversationDoesNotHaveTwoParticipants(int count)
    {
        var participants = Enumerable.Range(1, count).Select(i => (long)i).ToList();

        Assert.Throws<ArgumentException>(() => Conversation.Create(roomId: null, participants, isGroup: false, Now));
    }

    [Fact]
    public void Create_Should_Throw_WhenDirectConversationHasRoomId()
    {
        Assert.Throws<ArgumentException>(() => Conversation.Create(roomId: 7, participants: [1, 2], isGroup: false, Now));
    }
}
