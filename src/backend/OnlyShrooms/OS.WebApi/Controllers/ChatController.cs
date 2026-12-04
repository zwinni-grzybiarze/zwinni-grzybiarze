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
[RequireCurrentUser]
public class ChatController(IChatService service) : ControllerBase
{
    [HttpGet("rooms/{roomId}/messages")]
    public async Task<ActionResult<IEnumerable<ChatMessageResponse>>> GetHistory(
        string roomId,
        [FromQuery] DateTime? before,
        [FromQuery] Guid? beforeId,
        [FromQuery] int? limit,
        CancellationToken cancellationToken)
    {
        var caller = HttpContext.GetRequiredUserContext();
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
