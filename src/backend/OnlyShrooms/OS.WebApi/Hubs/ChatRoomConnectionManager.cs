using Microsoft.AspNetCore.SignalR;

namespace OS.WebApi.Hubs;

/// <summary>
/// Tracks active SignalR connection IDs per user so server-side membership removal
/// can immediately evict connections from chat groups.
/// </summary>
public sealed class ChatRoomConnectionManager(IHubContext<ChatHub> hubContext)
{
    private sealed class ConnectionState
    {
        public int? UserId { get; set; }
        public HashSet<string> Rooms { get; } = new(StringComparer.Ordinal);
    }

    private readonly Lock _sync = new();
    private readonly Dictionary<string, ConnectionState> _connections = new(StringComparer.Ordinal);
    private readonly Dictionary<int, HashSet<string>> _userConnections = [];

    public void Connect(string connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);

        lock (_sync)
        {
            _connections.TryAdd(connectionId, new ConnectionState());
        }
    }

    public bool Track(
        int userId,
        string connectionId,
        string roomId,
        CancellationToken connectionAborted = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(roomId);

        lock (_sync)
        {
            if (connectionAborted.IsCancellationRequested
                || !_connections.TryGetValue(connectionId, out var state))
            {
                return false;
            }

            if (state.UserId is int existingUserId && existingUserId != userId)
            {
                RemoveFromUserSetLocked(existingUserId, connectionId);
                state.Rooms.Clear();
            }

            state.UserId = userId;
            state.Rooms.Add(roomId);

            if (!_userConnections.TryGetValue(userId, out var connections))
            {
                connections = new HashSet<string>(StringComparer.Ordinal);
                _userConnections[userId] = connections;
            }

            connections.Add(connectionId);
            return true;
        }
    }

    public void UntrackRoom(string connectionId, string roomId)
    {
        if (string.IsNullOrWhiteSpace(connectionId) || string.IsNullOrWhiteSpace(roomId))
            return;

        lock (_sync)
        {
            if (_connections.TryGetValue(connectionId, out var state))
                state.Rooms.Remove(roomId);
        }
    }

    public void Untrack(string connectionId)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
            return;

        lock (_sync)
        {
            if (!_connections.Remove(connectionId, out var state))
                return;

            if (state.UserId is int userId)
                RemoveFromUserSetLocked(userId, connectionId);
        }
    }

    public Task RevokeRoomAccessAsync(string roomId, int userId, CancellationToken cancellationToken = default)
        => RevokeMatchingRoomsAsync(
            userId,
            r => string.Equals(r, roomId, StringComparison.Ordinal),
            cancellationToken);

    public Task RevokeAllRoomsAsync(int userId, CancellationToken cancellationToken = default)
        => RevokeMatchingRoomsAsync(userId, static _ => true, cancellationToken);

    public Task RevokeRoomsExceptAsync(
        int userId,
        IReadOnlySet<string> allowedRooms,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(allowedRooms);
        return RevokeMatchingRoomsAsync(userId, r => !allowedRooms.Contains(r), cancellationToken);
    }

    private async Task RevokeMatchingRoomsAsync(
        int userId,
        Func<string, bool> shouldRevoke,
        CancellationToken cancellationToken)
    {
        var revocations = SnapshotRevocationsLocked(userId, shouldRevoke);
        foreach (var (connectionId, roomId) in revocations)
        {
            await hubContext.Groups.RemoveFromGroupAsync(connectionId, roomId, cancellationToken);
            UntrackRoom(connectionId, roomId);
        }
    }

    private List<(string ConnectionId, string RoomId)> SnapshotRevocationsLocked(
        int userId,
        Func<string, bool> shouldRevoke)
    {
        var revocations = new List<(string ConnectionId, string RoomId)>();
        lock (_sync)
        {
            if (!_userConnections.TryGetValue(userId, out var connections) || connections.Count == 0)
                return revocations;

            foreach (var connectionId in connections)
            {
                if (!_connections.TryGetValue(connectionId, out var state) || state.Rooms.Count == 0)
                    continue;

                foreach (var roomId in state.Rooms)
                {
                    if (shouldRevoke(roomId))
                        revocations.Add((connectionId, roomId));
                }
            }
        }

        return revocations;
    }

    private void RemoveFromUserSetLocked(int userId, string connectionId)
    {
        if (!_userConnections.TryGetValue(userId, out var connections))
            return;

        connections.Remove(connectionId);
        if (connections.Count == 0)
            _userConnections.Remove(userId);
    }
}
