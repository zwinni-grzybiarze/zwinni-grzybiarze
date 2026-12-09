namespace OS.Interfaces.Services;

/// <summary>
/// Pushes task-assignment events to the assignee (e.g. via SignalR).
/// </summary>
public interface IZadanieAssignmentNotifier
{
    Task NotifyAssignedAsync(
        int zadanieId,
        int assignedToId,
        CancellationToken cancellationToken = default);
}
