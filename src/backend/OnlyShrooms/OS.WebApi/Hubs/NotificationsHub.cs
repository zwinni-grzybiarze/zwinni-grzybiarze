using Microsoft.AspNetCore.SignalR;

namespace OS.WebApi.Hubs;

/// <summary>
/// Temporary identity: clients JoinUser with their grzybiarz id (same pattern as
/// ChatHub query-string identity) until JWT lands on hubs. Do not treat as security.
/// </summary>
public sealed class NotificationsHub : Hub
{
    public const string TaskAssignedMethod = "TaskAssigned";

    public static string UserGroup(int userId) => $"user:{userId}";

    public async Task JoinUser(string userId)
    {
        if (!int.TryParse(userId, out var id) || id <= 0)
        {
            throw new HubException("userId must be a positive integer.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id));
    }

    public async Task LeaveUser(string userId)
    {
        if (!int.TryParse(userId, out var id) || id <= 0)
        {
            throw new HubException("userId must be a positive integer.");
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(id));
    }
}
