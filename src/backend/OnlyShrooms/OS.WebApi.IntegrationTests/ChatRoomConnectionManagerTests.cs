using Microsoft.AspNetCore.SignalR;
using OS.WebApi.Hubs;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed class ChatRoomConnectionManagerTests
{
    [TestMethod]
    public async Task RevokeMatchingRoomsAsync_WhenRemoveFromGroupFails_OnlyUntracksSucceededRemovals()
    {
        var groups = new RecordingGroupManager
        {
            ShouldFail = (_, roomId) => roomId == "room-2"
        };
        var manager = new ChatRoomConnectionManager(new FakeHubContext(groups));

        manager.Connect("conn-1");
        Assert.IsTrue(manager.Track(1, "conn-1", "room-1"));
        Assert.IsTrue(manager.Track(1, "conn-1", "room-2"));
        Assert.IsTrue(manager.Track(1, "conn-1", "room-3"));

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => manager.RevokeAllRoomsAsync(1));

        // room-1 succeeded and should be untracked; room-2 failed (and room-3 was not reached)
        // so both must remain tracked for retry.
        groups.ShouldFail = null;
        groups.Removed.Clear();

        await manager.RevokeAllRoomsAsync(1);

        Assert.HasCount(2, groups.Removed);
        CollectionAssert.AreEquivalent(
            new[] { ("conn-1", "room-2"), ("conn-1", "room-3") },
            groups.Removed);

        // Once all remaining removals succeed, nothing remains tracked.
        groups.Removed.Clear();
        await manager.RevokeAllRoomsAsync(1);
        Assert.IsEmpty(groups.Removed);
    }

    private sealed class FakeHubContext(IGroupManager groups) : IHubContext<ChatHub>
    {
        public IHubClients Clients => throw new NotSupportedException();
        public IGroupManager Groups => groups;
    }

    private sealed class RecordingGroupManager : IGroupManager
    {
        public Func<string, string, bool>? ShouldFail { get; set; }
        public List<(string ConnectionId, string RoomId)> Removed { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            if (ShouldFail?.Invoke(connectionId, groupName) == true)
                throw new InvalidOperationException("Simulated group removal failure.");

            Removed.Add((connectionId, groupName));
            return Task.CompletedTask;
        }
    }
}
