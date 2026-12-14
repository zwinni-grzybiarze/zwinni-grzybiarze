using Microsoft.AspNetCore.SignalR;
using OS.Interfaces.Services;
using OS.WebApi.Hubs;
using OS.WebApiDto;

namespace OS.WebApi.Infrastructure;

public sealed class SignalRZadanieAssignmentNotifier(
    IHubContext<NotificationsHub> hub) : IZadanieAssignmentNotifier
{
    public Task NotifyAssignedAsync(
        int zadanieId,
        int assignedToId,
        CancellationToken cancellationToken = default)
    {
        var payload = new TaskAssignedEvent
        {
            ZadanieId = zadanieId,
            AssignedToId = assignedToId,
        };

        return hub.Clients
            .Group(NotificationsHub.UserGroup(assignedToId))
            .SendAsync(NotificationsHub.TaskAssignedMethod, payload, cancellationToken);
    }
}
