using OS.Interfaces.Services;

namespace OS.Services.Tests;

internal sealed class FakeZadanieAssignmentNotifier : IZadanieAssignmentNotifier
{
    public List<(int ZadanieId, int AssignedToId)> Notifications { get; } = [];

    public Exception? ThrowOnNotify { get; set; }

    public Task NotifyAssignedAsync(
        int zadanieId,
        int assignedToId,
        CancellationToken cancellationToken = default)
    {
        if (ThrowOnNotify is not null)
        {
            throw ThrowOnNotify;
        }

        Notifications.Add((zadanieId, assignedToId));
        return Task.CompletedTask;
    }
}
