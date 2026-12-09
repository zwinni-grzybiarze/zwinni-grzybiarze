using OS.Interfaces.Services;

namespace OS.Services.Tests;

internal sealed class FakeZadanieAssignmentNotifier : IZadanieAssignmentNotifier
{
    public List<(int ZadanieId, int AssignedToId)> Notifications { get; } = [];

    public Task NotifyAssignedAsync(
        int zadanieId,
        int assignedToId,
        CancellationToken cancellationToken = default)
    {
        Notifications.Add((zadanieId, assignedToId));
        return Task.CompletedTask;
    }
}
