using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Mapping;

namespace OS.WebApi.Hubs;

[Authorize]
public sealed class ChatHub(
    IChatService chatService,
    CurrentUserResolver currentUserResolver,
    ChatRoomConnectionManager connectionManager) : Hub
{
    public async Task JoinRoom(string roomId)
    {
        var normalized = NormalizeRoomIdOrThrow(roomId);
        var ct = Context.ConnectionAborted;
        var caller = await ResolveCallerAsync(ct);
        await EnsureRoomAccessOrThrowAsync(normalized, caller, ct);

        if (!connectionManager.Track(caller.UserId, Context.ConnectionId, normalized, ct))
        {
            ct.ThrowIfCancellationRequested();
            throw new HubException("Nie można zapisać połączenia");
        }
        // Re-check membership and current role/profile after joining the SignalR group
        // so a concurrent removal, demotion, or deletion cannot leave the connection subscribed.
        var addedToGroup = false;
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, normalized, ct);
            addedToGroup = true;

            caller = await ResolveCallerAsync(ct);
            await EnsureRoomAccessOrThrowAsync(normalized, caller, ct);

            ct.ThrowIfCancellationRequested();
        }
        catch
        {
            connectionManager.UntrackRoom(Context.ConnectionId, normalized);
            if (addedToGroup)
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, normalized);
            throw;
        }
    }

    public async Task LeaveRoom(string roomId)
    {
        var normalized = NormalizeRoomIdOrThrow(roomId);
        connectionManager.UntrackRoom(Context.ConnectionId, normalized);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, normalized);
    }

    public override async Task OnConnectedAsync()
    {
        connectionManager.Connect(Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        connectionManager.Untrack(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendMessage(string roomId, string body)
    {
        try
        {
            var caller = await ResolveCallerAsync();
            var message = await chatService.SendAsync(roomId, body, caller);
            var dto = ChatMessageDtoMapper.ToResponse(message);
            await Clients.Group(message.RoomId).SendAsync("ReceiveMessage", dto);
        }
        catch (ValidationFailedException ex)
        {
            throw new HubException(ex.Message);
        }
        catch (ForbiddenException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    private async Task EnsureRoomAccessOrThrowAsync(string normalizedRoomId,
        UserContext caller,
        CancellationToken ct = default)
    {
        try
        {
            await chatService.GetHistoryAsync(normalizedRoomId, caller, limit: 1, cancellationToken: ct);
        }
        catch (ValidationFailedException ex)
        {
            throw new HubException(ex.Message);
        }
        catch (ForbiddenException ex)
        {
            throw new HubException(ex.Message);
        }
    }

    private async Task<UserContext> ResolveCallerAsync(CancellationToken ct = default)
    {
        var user = await currentUserResolver.ResolveAsync(Context.User, ct)
            ?? throw new HubException("A registered user profile is required.");
        return new UserContext(user.Id, user.Rola);
    }

    private static string NormalizeRoomIdOrThrow(string? roomId)
    {
        try
        {
            return ChatRooms.NormalizeRoomId(roomId);
        }
        catch (ValidationFailedException ex)
        {
            throw new HubException(ex.Message);
        }
    }
}
