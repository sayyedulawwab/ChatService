using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Hubs;

/// <summary>Group naming and membership changes shared by the hub and the REST controllers.</summary>
public static class RoomGroups
{
    public static string For(long roomId) => $"room-{roomId}";

    /// <summary>Adds or removes every live connection of a user, so open tabs follow REST joins and leaves.</summary>
    public static async Task Subscribe(IGroupManager groups, PresenceTracker presence, long userId, long roomId)
    {
        foreach (var connectionId in presence.ConnectionsOf(userId))
        {
            await groups.AddToGroupAsync(connectionId, For(roomId));
        }
    }

    public static async Task Unsubscribe(IGroupManager groups, PresenceTracker presence, long userId, long roomId)
    {
        foreach (var connectionId in presence.ConnectionsOf(userId))
        {
            await groups.RemoveFromGroupAsync(connectionId, For(roomId));
        }
    }
}
