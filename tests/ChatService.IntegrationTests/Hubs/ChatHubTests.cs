using System.Net;
using System.Net.Http.Json;
using ChatService.Application.Conversations;
using ChatService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace ChatService.IntegrationTests.Hubs;

public sealed class ChatHubTests(IntegrationTestFactory factory)
{
    private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task SendRoomMessage_ShouldReachOtherMembersAndBeStored_WhenSenderIsAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser member = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);
        await member.Client.PostAsync($"/api/v1/rooms/{roomId}/join", content: null, TestContext.Current.CancellationToken);

        await using HubConnection sender = factory.CreateHubConnection(owner.AccessToken);
        await using HubConnection receiver = factory.CreateHubConnection(member.AccessToken);
        var received = new TaskCompletionSource<MessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        receiver.On<MessageResponse>("ReceiveMessage", message => received.TrySetResult(message));
        await sender.StartAsync(TestContext.Current.CancellationToken);
        await receiver.StartAsync(TestContext.Current.CancellationToken);

        // Act
        MessageResponse sent = await sender.InvokeAsync<MessageResponse>("SendRoomMessage", roomId, "  Hello room  ", TestContext.Current.CancellationToken);

        // Assert
        MessageResponse delivered = await received.Task.WaitAsync(EventTimeout, TestContext.Current.CancellationToken);
        Assert.Equal(sent.Id, delivered.Id);
        Assert.Equal("Hello room", delivered.Content);
        Assert.Equal(owner.Id, delivered.SenderId);
        Assert.Equal("Jane", delivered.SenderName);

        MessagePageResponse? page = await member.Client.GetFromJsonAsync<MessagePageResponse>($"/api/v1/rooms/{roomId}/messages", TestContext.Current.CancellationToken);
        MessageResponse stored = Assert.Single(page!.Messages);
        Assert.Equal(sent.Id, stored.Id);
    }

    [Fact]
    public async Task SendRoomMessage_ShouldFailWithoutStoring_WhenSenderIsNotAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser outsider = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        await using HubConnection connection = factory.CreateHubConnection(outsider.AccessToken);
        await connection.StartAsync(TestContext.Current.CancellationToken);

        // Act
        HubException error = await Assert.ThrowsAsync<HubException>(() =>
            connection.InvokeAsync<MessageResponse>("SendRoomMessage", roomId, "Let me in", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("not a member", error.Message, StringComparison.Ordinal);

        MessagePageResponse? page = await owner.Client.GetFromJsonAsync<MessagePageResponse>($"/api/v1/rooms/{roomId}/messages", TestContext.Current.CancellationToken);
        Assert.Empty(page!.Messages);
    }

    [Fact]
    public async Task GetRoomMessages_ShouldReturnForbidden_WhenUserIsNotAMember()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser owner = await factory.CreateUserAsync("Jane");
        TestUser outsider = await factory.CreateUserAsync("John");
        Guid roomId = await RoomData.CreateAsync(owner);

        // Act
        HttpResponseMessage response = await outsider.Client.GetAsync($"/api/v1/rooms/{roomId}/messages", TestContext.Current.CancellationToken);

        // Assert
        await ProblemAssert.HasCodeAsync(response, HttpStatusCode.Forbidden, "Room.NotMember");
    }

    [Fact]
    public async Task SendDirectMessage_ShouldReachRecipientAndListTheConversation()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser sender = await factory.CreateUserAsync("Jane");
        TestUser recipient = await factory.CreateUserAsync("John");

        await using HubConnection senderConnection = factory.CreateHubConnection(sender.AccessToken);
        await using HubConnection recipientConnection = factory.CreateHubConnection(recipient.AccessToken);
        var received = new TaskCompletionSource<MessageResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        recipientConnection.On<MessageResponse, Guid>("ReceiveDirectMessage", (message, _) => received.TrySetResult(message));
        await senderConnection.StartAsync(TestContext.Current.CancellationToken);
        await recipientConnection.StartAsync(TestContext.Current.CancellationToken);

        // Act
        await senderConnection.InvokeAsync<MessageResponse>("SendDirectMessage", recipient.Id, "Hi John", TestContext.Current.CancellationToken);

        // Assert
        MessageResponse delivered = await received.Task.WaitAsync(EventTimeout, TestContext.Current.CancellationToken);
        Assert.Equal("Hi John", delivered.Content);
        Assert.Null(delivered.RoomId);

        List<DirectConversationResponse>? conversations = await recipient.Client.GetFromJsonAsync<List<DirectConversationResponse>>("/api/v1/conversations/direct", TestContext.Current.CancellationToken);
        DirectConversationResponse conversation = Assert.Single(conversations!);
        Assert.Equal(sender.Id, conversation.UserId);
        Assert.Equal("Hi John", conversation.LastMessage?.Content);
    }

    [Fact]
    public async Task SendDirectMessage_ShouldUseOneConversation_WhenBothUsersSendTheirFirstMessageAtOnce()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        TestUser jane = await factory.CreateUserAsync("Jane");
        TestUser john = await factory.CreateUserAsync("John");

        await using HubConnection janeConnection = factory.CreateHubConnection(jane.AccessToken);
        await using HubConnection johnConnection = factory.CreateHubConnection(john.AccessToken);
        await janeConnection.StartAsync(TestContext.Current.CancellationToken);
        await johnConnection.StartAsync(TestContext.Current.CancellationToken);

        // Act
        MessageResponse[] sent = await Task.WhenAll(
            janeConnection.InvokeAsync<MessageResponse>("SendDirectMessage", john.Id, "Hi John", TestContext.Current.CancellationToken),
            johnConnection.InvokeAsync<MessageResponse>("SendDirectMessage", jane.Id, "Hi Jane", TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(sent[0].ConversationId, sent[1].ConversationId);

        MessagePageResponse? page = await jane.Client.GetFromJsonAsync<MessagePageResponse>($"/api/v1/conversations/direct/{john.Id}/messages", TestContext.Current.CancellationToken);
        Assert.Equal(2, page!.Messages.Count);
    }

    [Fact]
    public async Task Connect_ShouldFail_WhenNoTokenIsSent()
    {
        // Arrange
        await factory.ResetDatabasesAsync();
        await using HubConnection connection = factory.CreateHubConnection(accessToken: null);

        // Act
        Exception error = await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync(TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("401", error.Message, StringComparison.Ordinal);
    }
}
