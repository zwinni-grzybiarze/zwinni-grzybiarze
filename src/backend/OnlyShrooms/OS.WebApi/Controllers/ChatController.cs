using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using OS.Interfaces.Services;
using OS.Model;
using OS.WebApi.Infrastructure;
using OS.WebApi.Mapping;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController(IChatService service, CurrentUserResolver currentUserResolver) : ControllerBase
{
    [HttpGet("rooms/{roomId}/messages")]
    public async Task<ActionResult<IEnumerable<ChatMessageResponse>>> GetHistory(
        string roomId,
        [FromQuery] DateTime? before,
        [FromQuery] Guid? beforeId,
        [FromQuery] int? limit,
        CancellationToken cancellationToken)
    {
        var caller = await currentUserResolver.ResolveContextAsync(User, cancellationToken);
        if (caller is null) return Forbid();
        var items = await service.GetHistoryAsync(
            roomId,
            caller,
            before,
            beforeId,
            limit ?? ChatRooms.DefaultHistoryLimit,
            cancellationToken);

        return Ok(items.Select(ChatMessageDtoMapper.ToResponse).ToArray());
    }
}
