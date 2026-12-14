using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace OS.WebApi.Hubs;

/// <summary>
/// Authenticated push hub: user group membership comes from JWT claims, never from client input.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub
{
    public const string TaskAssignedMethod = "TaskAssigned";

    public static string UserGroup(int userId) => $"user:{userId}";

    public async Task JoinUser()
    {
        var id = RequireAuthenticatedUserId();
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(id));
    }

    public async Task LeaveUser()
    {
        var id = RequireAuthenticatedUserId();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, UserGroup(id));
    }

    private int RequireAuthenticatedUserId()
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        if (!int.TryParse(raw, out var id) || id <= 0)
        {
            throw new HubException("Authenticated user id is missing.");
        }

        return id;
    }
}
