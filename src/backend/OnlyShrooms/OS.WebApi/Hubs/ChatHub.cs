using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Mapping;

namespace OS.WebApi.Hubs;

[Authorize]
public sealed class ChatHub(IChatService chatService, CurrentUserResolver currentUserResolver) : Hub
{
    public async Task JoinRoom(string roomId)
    {
        var normalized = NormalizeRoomIdOrThrow(roomId);
        var caller = await ResolveCallerAsync();
        await chatService.GetHistoryAsync(normalized, caller, limit: 1);
        await Groups.AddToGroupAsync(Context.ConnectionId, normalized);
    }

    public async Task LeaveRoom(string roomId)
    {
        var normalized = NormalizeRoomIdOrThrow(roomId);
        var caller = await ResolveCallerAsync();
        await chatService.GetHistoryAsync(normalized, caller, limit: 1);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, normalized);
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

    private async Task<UserContext> ResolveCallerAsync() =>
        await currentUserResolver.ResolveContextAsync(Context.User)
        ?? throw new HubException("A registered user profile is required.");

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
