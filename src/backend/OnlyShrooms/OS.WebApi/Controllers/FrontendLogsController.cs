using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OS.WebApi.Infrastructure.Logging;
using OS.WebApiDto;

namespace OS.WebApi.Controllers;

[ApiController]
[Route("api/logs")]
[AllowAnonymous]
public class FrontendLogsController(LogFileStore logs) : ControllerBase
{
    [HttpPost("frontend")]
    [EnableRateLimiting("frontend-logs")]
    [RequestSizeLimit(32_768)]
    public IActionResult Ingest([FromBody] FrontendLogBatchRequest request)
    {
        var events = request.Events;
        if (events.Count is 0 or > 20)
            return BadRequest();

        foreach (var entry in events)
        {
            if (string.IsNullOrWhiteSpace(entry.Message))
                continue;

            var level = LogLineFormatter.LevelToken(entry.Level);
            if (level is not ("WRN" or "ERR" or "FTL"))
                continue;

            var eventId = EventIds.Normalize(entry.EventId);
            var loggerName = string.IsNullOrWhiteSpace(entry.Logger) ? "frontend" : entry.Logger.Trim();
            var message = $"{loggerName}: {entry.Message.Trim()}";
            logs.AppendFrontend(eventId, level, message, entry.Exception);
        }

        return NoContent();
    }
}
