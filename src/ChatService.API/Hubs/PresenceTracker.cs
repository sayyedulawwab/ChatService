namespace ChatService.API.Hubs;

/// <summary>
/// Which users are connected to the hub, and through which connections.
/// In memory, so it is correct for a single instance only; running several instances
/// needs a shared store (Redis) and a SignalR backplane.
/// </summary>
public sealed class PresenceTracker
{
    private readonly Dictionary<Guid, HashSet<string>> _connectionsByUser = [];
    private readonly Lock _lock = new();

    /// <returns>True when this is the user's first connection, so they just came online.</returns>
    public bool Connected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByUser.TryGetValue(userId, out HashSet<string>? connections))
            {
                connections = [];
                _connectionsByUser[userId] = connections;
            }

            connections.Add(connectionId);

            return connections.Count == 1;
        }
    }

    /// <returns>True when that was the user's last connection, so they just went offline.</returns>
    public bool Disconnected(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connectionsByUser.TryGetValue(userId, out HashSet<string>? connections))
            {
                return false;
            }

            connections.Remove(connectionId);

            if (connections.Count > 0)
            {
                return false;
            }

            _connectionsByUser.Remove(userId);

            return true;
        }
    }

    public IReadOnlyList<Guid> OnlineUsers()
    {
        lock (_lock)
        {
            return [.. _connectionsByUser.Keys];
        }
    }

    public IReadOnlyList<string> ConnectionsOf(Guid userId)
    {
        lock (_lock)
        {
            return _connectionsByUser.TryGetValue(userId, out HashSet<string>? connections) ? [.. connections] : [];
        }
    }
}
