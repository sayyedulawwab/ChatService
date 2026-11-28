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
    public void CreateDirect_Should_SortParticipants_SoEitherUserFindsTheSameConversation()
    {
        var conversation = Conversation.CreateDirect(9, 4, Now);

        Assert.Equal([4L, 9L], conversation.Participants);
        Assert.Equal(9, conversation.OtherParticipant(4));
        Assert.Equal(4, conversation.OtherParticipant(9));
    }

    [Fact]
    public void DirectKey_Should_BeTheSameWhicheverUserStarts_AndNullForRooms()
    {
        Assert.Equal("4:9", Conversation.CreateDirect(9, 4, Now).DirectKey);
        Assert.Equal("4:9", Conversation.CreateDirect(4, 9, Now).DirectKey);
        Assert.Null(Conversation.CreateForRoom(7, Now).DirectKey);
    }

    [Fact]
    public void CreateDirect_Should_Throw_WhenBothParticipantsAreTheSameUser()
    {
        Assert.Throws<ArgumentException>(() => Conversation.CreateDirect(4, 4, Now));
    }

    [Fact]
    public void OtherParticipant_Should_Throw_ForRoomConversationOrNonParticipant()
    {
        Assert.Throws<InvalidOperationException>(() => Conversation.CreateForRoom(7, Now).OtherParticipant(1));
        Assert.Throws<InvalidOperationException>(() => Conversation.CreateDirect(1, 2, Now).OtherParticipant(3));
    }

    [Fact]
    public void MarkActivity_Should_OnlyMoveUpdatedOnForward()
    {
        var conversation = Conversation.CreateForRoom(7, Now);

        conversation.MarkActivity(Now.AddMinutes(5));
        conversation.MarkActivity(Now.AddMinutes(1));

        Assert.Equal(Now.AddMinutes(5), conversation.UpdatedOn);
    }

    [Fact]
    public void Create_Should_Throw_WhenDirectConversationHasRoomId()
    {
        Assert.Throws<ArgumentException>(() => Conversation.Create(roomId: 7, participants: [1, 2], isGroup: false, Now));
    }
}
