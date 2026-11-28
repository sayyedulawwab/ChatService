using System.Globalization;
using Microsoft.AspNetCore.SignalR;

namespace ChatService.API.Hubs;

/// <summary>Group naming and membership changes shared by the hub and the REST controllers.</summary>
public static class RoomGroups
{
    public static string For(Guid roomId) => string.Create(CultureInfo.InvariantCulture, $"room-{roomId}");

    /// <summary>Adds every live connection of a user, so open tabs follow REST creates and joins.</summary>
    public static async Task SubscribeAsync(IGroupManager groups, PresenceTracker presence, Guid userId, Guid roomId)
    {
        foreach (string connectionId in presence.ConnectionsOf(userId))
        {
            await groups.AddToGroupAsync(connectionId, For(roomId));
        }
    }

    /// <summary>Removes every live connection of a user, so open tabs stop receiving a room they left.</summary>
    public static async Task UnsubscribeAsync(IGroupManager groups, PresenceTracker presence, Guid userId, Guid roomId)
    {
        foreach (string connectionId in presence.ConnectionsOf(userId))
        {
            await groups.RemoveFromGroupAsync(connectionId, For(roomId));
        }
    }
}
